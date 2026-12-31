using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Controls
{
    public partial class CameraMoveControl : UserControl
    {
        private Camera camera;

        private Class.CustomDelegates.ActivateMethod updateGL;
        private Class.CustomDelegates.ActivateMethod UpdateCameraMatrix;

        private bool CameraModeChangedIsEneable = false;

        /// <summary>
        /// Set by MainForm so this control can push a new target FOV back up to the
        /// smooth-zoom state (Ctrl+Wheel) without this control knowing about the
        /// projection matrix / render loop at all.
        /// </summary>
        public Action<float> FovTargetSetter = null;

        public CameraMoveControl(ref Camera camera, Class.CustomDelegates.ActivateMethod updateGL, Class.CustomDelegates.ActivateMethod UpdateCameraMatrix)
        {
            this.camera = camera;
            this.updateGL = updateGL;
            this.UpdateCameraMatrix = UpdateCameraMatrix;
            InitializeComponent();
            EnsureSpeedLabelVisible();
            comboBoxCameraMode.SelectedIndex = 0;
            CameraModeChangedIsEneable = true;

            // "Hide Move Camera Page" option: hides the Move Camera drag pads (label +
            // strafe/in-out picture boxes) without touching their event wiring or the
            // camera-drag logic itself - just visually removed so they can't be clicked.
            ApplyHideMoveCameraPage();

            // FOV option hidden from the UI: same visual-only approach as above. InitFov/
            // SyncFovDisplay/trackBarFov_Scroll and Globals.FOV all keep working exactly as
            // before - the control is just not shown anymore.
            labelFovValue.Visible = false;
            labelMoveCamText.AutoEllipsis = true; // one line, the Arabic font is wider
            trackBarFov.Visible = false;

            comboBoxCameraMode.MouseWheel += ComboBoxCameraMode_MouseWheel;
            trackBarCamSpeed.MouseWheel += TrackBarCamSpeed_MouseWheel;
        }

        internal void RememberControls(Dictionary<string, int> settings)
        {
            settings["CamSpeed"] = trackBarCamSpeed.Value;
            settings["CamMode"] = comboBoxCameraMode.SelectedIndex;
            settings["GridEnabled"] = Globals.CamGridEnable ? 1 : 0;
            settings["GridSize"] = Globals.CamGridvalue;
        }

        internal void RestoreControls(Dictionary<string, int> settings)
        {
            if (settings.TryGetValue("CamSpeed", out int speed))
                trackBarCamSpeed.Value = Math.Max(trackBarCamSpeed.Minimum, Math.Min(trackBarCamSpeed.Maximum, speed));
            trackBarCamSpeed_Scroll(trackBarCamSpeed, EventArgs.Empty);
            if (settings.TryGetValue("CamMode", out int mode) && mode >= 0 && mode < comboBoxCameraMode.Items.Count)
                comboBoxCameraMode.SelectedIndex = mode;
            if (settings.TryGetValue("GridEnabled", out int grid)) Globals.CamGridEnable = grid != 0;
            if (settings.TryGetValue("GridSize", out int size)) textBoxGridSize.Text = Math.Max(1, size).ToString();
        }

        /// <summary>
        /// "Cam speed" caption used to disappear (covered by the native TrackBar / clipped by a
        /// too-short auto-size box under Wine). It now has its own fixed box above the slider, is
        /// brought to the front and never hidden.
        /// </summary>
        private void EnsureSpeedLabelVisible()
        {
            labelCamSpeedPercentage.Visible = true;
            labelCamSpeedPercentage.BringToFront();
        }

        public void ResetCamera() 
        {
            CameraModeChangedIsEneable = false;
            comboBoxCameraMode.SelectedIndex = 0;
            camera.ResetCameraToZero();
            CameraModeChangedIsEneable = true;
            UpdateCameraMatrix();
            updateGL();
        }

        /// <summary>
        /// Applies Globals.HideMoveCameraPage: hides (or re-shows) labelMoveCamText,
        /// pictureBoxMoveCamStrafe and pictureBoxMoveCamInOut. Called once from the constructor
        /// and again from MainForm right after the Options dialog saves the setting, so the
        /// change takes effect immediately without needing a restart.
        /// </summary>
        public void ApplyHideMoveCameraPage()
        {
            bool visible = !Globals.HideMoveCameraPage;
            labelMoveCamText.Visible = visible;
            pictureBoxMoveCamStrafe.Visible = visible;
            pictureBoxMoveCamInOut.Visible = visible;
        }

        #region FOV (Ctrl+Wheel smooth zoom)

        private void UpdateFovLabel(int degrees)
        {
            labelFovValue.Text = string.Format(Lang.GetText(eLang.CameraMoveControlFovLabel), degrees) + "\u00B0";
        }

        /// <summary>
        /// Called once at startup with Globals.FOV to put the track bar/label in sync
        /// with whatever FOV the camera actually starts at.
        /// </summary>
        public void InitFov(float currentDegrees)
        {
            int v = (int)Math.Round(currentDegrees);
            if (v < trackBarFov.Minimum) v = trackBarFov.Minimum;
            if (v > trackBarFov.Maximum) v = trackBarFov.Maximum;
            trackBarFov.Value = v;
            UpdateFovLabel(v);
        }

        /// <summary>
        /// Called every frame while the smooth FOV transition (MainForm's Ctrl+Wheel
        /// handler) is easing toward its target, so the track bar/label track the
        /// animation instead of jumping straight to the final value.
        /// </summary>
        public void SyncFovDisplay(float targetDegrees)
        {
            int v = (int)Math.Round(targetDegrees);
            if (v < trackBarFov.Minimum) v = trackBarFov.Minimum;
            if (v > trackBarFov.Maximum) v = trackBarFov.Maximum;
            if (trackBarFov.Value != v) trackBarFov.Value = v;
            UpdateFovLabel(v);
        }

        private void trackBarFov_Scroll(object sender, EventArgs e)
        {
            UpdateFovLabel(trackBarFov.Value);
            FovTargetSetter?.Invoke(trackBarFov.Value);
        }

        private void labelFovValue_DoubleClick(object sender, EventArgs e)
        {
            SyncFovDisplay(60f);
            FovTargetSetter?.Invoke(60f);
        }

        #endregion

        /// <summary>
        /// Sets the camera mode combo box to Fly (index 0) or Orbit (index 1), which fires
        /// comboBoxCameraMode_SelectedIndexChanged and switches the actual camera through the
        /// normal path (camera.SetToFlyMode/SetToOrbitMode) - used by the MainForm Alt+1 /
        /// Alt+2 keyboard shortcuts so the combo box stays in sync with the shortcut.
        /// </summary>
        /// <summary>Shows the shortcut next to the Fly / Orbit entries of the mode list, e.g. "Fly (Alt + 1)". Keeps the current selection.</summary>
        public void SetModeShortcutHints(string flyShortcut, string orbitShortcut)
        {
            int selected = comboBoxCameraMode.SelectedIndex;
            bool oldEnable = CameraModeChangedIsEneable;
            CameraModeChangedIsEneable = false;
            comboBoxCameraMode.Items[0] = AddHint(Lang.GetText(eLang.CameraMode_Fly), flyShortcut);
            comboBoxCameraMode.Items[1] = AddHint(Lang.GetText(eLang.CameraMode_Orbit), orbitShortcut);
            comboBoxCameraMode.SelectedIndex = selected;
            CameraModeChangedIsEneable = oldEnable;
        }

        private static string AddHint(string text, string shortcut)
        {
            return string.IsNullOrEmpty(shortcut) ? text : text + " (" + shortcut + ")";
        }

        public void SetCameraModeFly()
        {
            comboBoxCameraMode.SelectedIndex = 0;
        }

        public void SetCameraModeOrbit()
        {
            comboBoxCameraMode.SelectedIndex = 1;
        }


        private void TrackBarCamSpeed_MouseWheel(object sender, MouseEventArgs e)
        {
            ((HandledMouseEventArgs)e).Handled = true;
            if (e.X >= 0 && e.Y >= 0 && e.X < trackBarCamSpeed.Width && e.Y < trackBarCamSpeed.Height)
            {
                ((HandledMouseEventArgs)e).Handled = false;
            }
        }

        private void ComboBoxCameraMode_MouseWheel(object sender, MouseEventArgs e)
        {
            ((HandledMouseEventArgs)e).Handled = !((ComboBox)sender).DroppedDown;
        }

        private void trackBarCamSpeed_Scroll(object sender, EventArgs e)
        {
            float newValue;
            if (trackBarCamSpeed.Value > 50)
            { newValue = 100.0f + ((trackBarCamSpeed.Value - 50) * 8f); }
            else
            { newValue = (trackBarCamSpeed.Value / 50.0f) * 100f; }
            if (newValue < 1f)
            { newValue = 1f; }
            else if (newValue > 96f && newValue < 114f)
            { newValue = 100f; }

            labelCamSpeedPercentage.Text = Lang.GetTextOr(eLang.labelCamSpeedPercentage, "Cam speed:") +" "+ ((int)newValue).ToString().PadLeft(3) + "%";
            camera.CamSpeedMultiplier = newValue / 100.0f;
        }

        private void comboBoxCameraMode_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (CameraModeChangedIsEneable)
            {
                switch (comboBoxCameraMode.SelectedIndex)
                {
                    case 0: // Fly
                        camera.SetToFlyMode();

                        break;
                    case 1: // Orbit
                        camera.SetToOrbitMode();
                        break;
                    case 2: // Top
                        camera.setCameraMode_LookDirection(Camera.LookDirection.TOP);
                        break;
                    case 3: // Bottom
                        camera.setCameraMode_LookDirection(Camera.LookDirection.BOTTOM);
                        break;
                    case 4: // Left
                        camera.setCameraMode_LookDirection(Camera.LookDirection.LEFT);
                        break;
                    case 5: // Right
                        camera.setCameraMode_LookDirection(Camera.LookDirection.RIGHT);
                        break;
                    case 6: // Front
                        camera.setCameraMode_LookDirection(Camera.LookDirection.FRONT);
                        break;
                    case 7: // Back
                        camera.setCameraMode_LookDirection(Camera.LookDirection.BACK);
                        break;
                }
                UpdateCameraMatrix();
                updateGL();
            }
        }

        private void buttonGrid_Click(object sender, EventArgs e)
        {
            Globals.CamGridEnable = !Globals.CamGridEnable;
            updateGL();
        }

        private void textBoxGridSize_TextChanged(object sender, EventArgs e)
        {
            int value = 100;
            if (int.TryParse(textBoxGridSize.Text, out value))
            {
                Globals.CamGridvalue = value;
                updateGL();
            }
            else 
            {
                Globals.CamGridvalue = 100;
                textBoxGridSize.Text = "100";
                updateGL();
            }
        }

        private void textBoxGridSize_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsDigit(e.KeyChar))
            {
                if (textBoxGridSize.SelectionStart < textBoxGridSize.TextLength)
                {
                    int CacheSelectionStart = textBoxGridSize.SelectionStart;
                    StringBuilder sb = new StringBuilder(textBoxGridSize.Text);
                    sb[textBoxGridSize.SelectionStart] = e.KeyChar;
                    textBoxGridSize.Text = sb.ToString();
                    textBoxGridSize.SelectionStart = CacheSelectionStart + 1;
                }
            }
            e.Handled = true;
        }

        bool moveCam_Invert = false;
        int moveCam_InOut_lastPosY = 0;
        bool moveCam_InOut_mouseDown = false;
        bool moveCam_strafe_mouseDown = false;

        public bool isControlDown = false;

        /// <summary>
        /// Set by MainForm. When non-null, called on every strafe-pad drag move BEFORE rotating
        /// the free editor camera - used so this same pad can rotate the previewed CAM
        /// keyframe's own look direction instead, while Camera View (E) is active. Returns true
        /// if it handled the movement (Camera View was active), in which case the free camera is
        /// NOT touched this move; returns false to fall through to the normal free-camera
        /// rotation below (Camera View not active). Receives the raw mouse X/Y (not a delta -
        /// this control doesn't track its own last-position state for that, MainForm already
        /// does via the same Camera-owned lastMouseX/Y pattern) and the current invert flag
        /// (right-drag inverts, same as this control's own left/right button convention below).
        /// </summary>
        public Func<int, int, bool, bool> CameraViewRotateHandler = null;

        /// <summary>
        /// Set by MainForm. Fired on every strafe-pad mouse-down so the redirected handler above
        /// can reset its own delta-tracking state, mirroring camera.resetMouseStuff() below.
        /// </summary>
        public Action CameraViewRotateReset = null;

        private void pictureBoxMoveCamStrafe_MouseMove(object sender, MouseEventArgs e)
        {
            if (moveCam_strafe_mouseDown)
            {
                bool handled = CameraViewRotateHandler != null && CameraViewRotateHandler(e.X, e.Y, moveCam_Invert);
                if (!handled)
                {
                    camera.updateCameraOffsetMatrixWithMouse(isControlDown, e.X, e.Y, moveCam_Invert);
                    UpdateCameraMatrix();
                    updateGL();
                }
            }
        }

        private void pictureBoxMoveCamStrafe_MouseUp(object sender, MouseEventArgs e)
        {
            camera.resetMouseStuff();
            camera.SaveCameraPosition();
            moveCam_strafe_mouseDown = false;
            moveCam_Invert = false;
        }

        private void pictureBoxMoveCamStrafe_MouseDown(object sender, MouseEventArgs e)
        {
            camera.resetMouseStuff();
            camera.SaveCameraPosition();
            CameraViewRotateReset?.Invoke();
            moveCam_strafe_mouseDown = true;
            if (e.Button == MouseButtons.Right)
            {
                moveCam_Invert = true;
            }
            if (e.Button == MouseButtons.Left)
            {
                moveCam_Invert = false;
            }
        }

        private void pictureBoxMoveCamStrafe_MouseLeave(object sender, EventArgs e)
        {
            camera.resetMouseStuff();
            moveCam_strafe_mouseDown = false;
            moveCam_Invert = false;
        }


    
        private void pictureBoxMoveCamInOut_MouseMove(object sender, MouseEventArgs e)
        {
            if (moveCam_InOut_mouseDown)
            {
                camera.resetMouseStuff();
                camera.updateCameraMatrixWithScrollWheel((e.Y - moveCam_InOut_lastPosY) * -10, moveCam_Invert);
                camera.SaveCameraPosition();
                moveCam_InOut_lastPosY = e.Y;
                UpdateCameraMatrix();
                updateGL();
            }
        }

        private void pictureBoxMoveCamInOut_MouseUp(object sender, MouseEventArgs e)
        {
            moveCam_InOut_mouseDown = false;
            moveCam_Invert = false;
        }

        private void pictureBoxMoveCamInOut_MouseDown(object sender, MouseEventArgs e)
        {
            moveCam_InOut_mouseDown = true;
            moveCam_InOut_lastPosY = e.Y;
            if (e.Button == MouseButtons.Right)
            {
                moveCam_Invert = true;    
            }
            if (e.Button == MouseButtons.Left)
            {
                moveCam_Invert = false;
            }
        }

        private void pictureBoxMoveCamInOut_MouseLeave(object sender, EventArgs e)
        {
            moveCam_InOut_mouseDown = false;
        }


        public void StartUpdateTranslation()
        {
            Match speed = Regex.Match(labelCamSpeedPercentage.Text, @" *\d+%");
            labelCamSpeedPercentage.Text = Lang.GetTextOr(eLang.labelCamSpeedPercentage, "Cam speed:") + (speed.Success ? speed.Value : " 100%");
            int mode = Math.Max(0, comboBoxCameraMode.SelectedIndex);
            buttonGrid.Text = Lang.GetText(eLang.buttonGrid);
            labelCamModeText.Text = Lang.GetText(eLang.labelCamModeText);
            labelMoveCamText.Text = Lang.GetText(eLang.labelMoveCamText);
            CameraModeChangedIsEneable = false;
            comboBoxCameraMode.Items[0] = Lang.GetText(eLang.CameraMode_Fly);
            comboBoxCameraMode.Items[1] = Lang.GetText(eLang.CameraMode_Orbit);
            comboBoxCameraMode.Items[2] = Lang.GetText(eLang.CameraMode_Top);
            comboBoxCameraMode.Items[3] = Lang.GetText(eLang.CameraMode_Bottom);
            comboBoxCameraMode.Items[4] = Lang.GetText(eLang.CameraMode_Left);
            comboBoxCameraMode.Items[5] = Lang.GetText(eLang.CameraMode_Right);
            comboBoxCameraMode.Items[6] = Lang.GetText(eLang.CameraMode_Front);
            comboBoxCameraMode.Items[7] = Lang.GetText(eLang.CameraMode_Back);
            comboBoxCameraMode.SelectedIndex = mode;
            CameraModeChangedIsEneable = true;
        }

    }
}
