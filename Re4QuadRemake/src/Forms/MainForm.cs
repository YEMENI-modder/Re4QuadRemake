using SM = Re4QuadExtremeEditor.src.Class.ShortcutManager;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.MyProperty;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.MyProperty._EFF_Property;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Controls;
using Re4QuadExtremeEditor.src.JSON;
using System.IO;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    public partial class MainForm : Form
    {
        GLControl glControl;

        CameraMoveControl cameraMove;
        ObjectMoveControl objectMove;
        OrientationControl orientationControl;

        Re4QuadExtremeEditor.src.Controls.PerformanceLabelTracker performanceTracker;

        #region Camera // variaveis para a camera
        Camera camera = new Camera();
        Matrix4 camMtx = Matrix4.Identity;
        Matrix4 ProjMatrix;

        // smooth FOV transition state (degrees) - Ctrl+Wheel eases fovCurrent toward
        // fovTarget every frame in GlControl_Paint instead of jumping instantly
        private float fovCurrent = 60f;
        private float fovTarget = 60f;
        private long lastFovStopwatchMs = -1;
        private readonly System.Diagnostics.Stopwatch fovStopwatch = System.Diagnostics.Stopwatch.StartNew();

        private void SetFovTarget(float degrees)
        {
            if (degrees < 20f) degrees = 20f;
            if (degrees > 130f) degrees = 130f;
            fovTarget = degrees;
        }

        #region Render loop // Application.Idle-driven render+camera loop (replaces the old renderTimer/myTimer pair)

        // Camera rotation while flying (left-mouse-drag in FLY mode, no Ctrl) used to apply
        // immediately inside GlControl_MouseMove, once per raw WM_MOUSEMOVE message. That
        // message competed with renderTimer's own WM_TIMER tick for the same UI-thread message
        // queue, and WM_MOUSEMOVE floods far more heavily while simultaneously walking (WASD)
        // and turning the camera than while just walking - producing visible stutter only in
        // that combined case. Fix (matching the reference project's render-loop design):
        // GlControl_MouseMove now only accumulates the raw delta into these two fields; the
        // actual rotation is applied exactly once per rendered frame, from inside the render
        // loop below (UpdateCameraPerFrame), via Camera.ApplyLookDelta. See GlControl_MouseMove
        // for where these are written and UpdateCameraPerFrame for where they're consumed.
        private float pendingLookDX = 0f, pendingLookDY = 0f;

        // Replaces the previous renderTimer (System.Windows.Forms.Timer, WM_TIMER-paced) and
        // myTimer (10ms WASD-movement timer). Both are gone: this single Application.Idle loop
        // now drives camera movement and redraws together, once per idle cycle, so the two can
        // never fight over the UI thread's message queue the way a WM_TIMER tick and a flood of
        // WM_MOUSEMOVE messages could.
        //
        // This project tried an Application.Idle loop once before and reverted it after a silent
        // crash on load under Winlator - that version used a P/Invoke PeekMessage(...) call to
        // detect "no more messages queued", and the struct marshaling for that call never reached
        // managed code correctly under Wine/Mono's translation layer. AppStillIdle below avoids
        // that specific P/Invoke entirely: Application.Idle itself only fires once the message
        // queue the idle event normally covers is already empty, so there is no need to
        // separately re-detect "still idle" with PeekMessage - the while loop's own condition
        // checks (control still valid, not disposed) are enough, and the loop naturally yields
        // back to the message pump on each WM_PAINT/system message because Invalidate+Update
        // below processes it synchronously before the next iteration starts.
        private bool renderLoopStarted = false;
        private readonly System.Diagnostics.Stopwatch renderLoopClock = System.Diagnostics.Stopwatch.StartNew();
        private double nextRenderLoopTick = 0;
        private long lastCameraFrameTick = -1;
        private bool uiMenuActive = false;
        private int lastMenuRenderTick = 0;

        private void StartRenderLoop()
        {
            if (!renderLoopStarted)
            {
                renderLoopStarted = true;
                Application.Idle += RenderLoop_Idle;
            }
        }

        private void RenderLoop_Idle(object sender, EventArgs e)
        {
            // View-menu limiter: 0 means "unlimited" with a 240 fps safety cap, same mapping
            // ApplyRenderTimerInterval used before.
            double targetFps = Globals.TargetFPS > 0 ? Globals.TargetFPS : 240.0;
            double frameTime = System.Diagnostics.Stopwatch.Frequency / targetFps;

            // When VSync is active the buffer swap itself blocks until the monitor's refresh -
            // that's already perfect pacing. Adding the software frameTime limiter on top of
            // VSync would make the two rates beat against each other (e.g. a 240fps cap vs a
            // 144Hz screen), producing uneven frame cadence. So: no software waiting at all while
            // VSync is pacing things; only pace in software when VSync is off.
            bool vsyncPaced = false;
            try { vsyncPaced = glControl != null && !glControl.IsDisposed && glControl.VSync; } catch { }

            while (glControl != null && !glControl.IsDisposed && glControl.Visible
                && !IsDisposed && !Disposing)
            {
                if (!glResourcesLoaded)
                {
                    return; // GlControl_Load hasn't finished yet; try again next Idle cycle
                }

                // While a menu popup is open, throttle GL work to ~30fps instead of full rate -
                // keeps the 3D view breathing without competing with menu hover/click messages.
                if (uiMenuActive)
                {
                    int nowMs = Environment.TickCount;
                    if (nowMs - lastMenuRenderTick >= 33)
                    {
                        lastMenuRenderTick = nowMs;
                    }
                    else
                    {
                        System.Threading.Thread.Sleep(4);
                        continue;
                    }
                }

                if (!vsyncPaced)
                {
                    double now = renderLoopClock.ElapsedTicks;

                    if (nextRenderLoopTick < now - frameTime * 2)
                    {
                        nextRenderLoopTick = now; // fell far behind (e.g. after a long dialog), resync instead of burst-catching-up
                    }

                    if (now < nextRenderLoopTick)
                    {
                        double remainingMs = (nextRenderLoopTick - now) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                        if (remainingMs > 2.0)
                        {
                            System.Threading.Thread.Sleep(1);
                            return; // give the message pump a chance to run; Application.Idle will re-fire
                        }
                        System.Threading.SpinWait.SpinUntil(() => renderLoopClock.ElapsedTicks >= nextRenderLoopTick, 2);
                        continue;
                    }

                    nextRenderLoopTick = Math.Max(now, nextRenderLoopTick) + frameTime;
                }

                // Advance camera input exactly once per frame, dt-scaled - this is what replaces
                // both myTimer's fixed-10ms WASD tick and GlControl_MouseMove's old immediate
                // mouse-rotate path.
                long frameTick = renderLoopClock.ElapsedTicks;
                double camDt = lastCameraFrameTick < 0
                    ? 0.0071
                    : (frameTick - lastCameraFrameTick) / (double)System.Diagnostics.Stopwatch.Frequency;
                lastCameraFrameTick = frameTick;
                if (camDt > 0.05) camDt = 0.05; // clamp so a stall (e.g. a blocking dialog) can't produce one huge camera jump
                UpdateCameraPerFrame(camDt);

                glControl.Invalidate();
                glControl.Update(); // force synchronous paint -> renders + swaps

                // Application.Idle only fires once per actual idle period; returning here
                // (instead of looping unconditionally) lets the message pump process whatever
                // just arrived (mouse/keyboard/menu) before the next Idle cycle re-enters this
                // loop, which is what keeps the UI thread responsive under both real Windows and
                // Winlator's Wine/Mono translation.
                return;
            }
        }

        /// <summary>
        /// Recomputes the effective target FPS used by RenderLoop_Idle. Kept as a separate call
        /// (same name/call-sites as the old Timer-interval version) so BuildFpsLimitMenu and
        /// GlControl_Load don't need to change - RenderLoop_Idle just reads Globals.TargetFPS
        /// directly each iteration, so this is now a no-op kept for call-site compatibility.
        /// </summary>
        private void ApplyRenderTimerInterval()
        {
            // Intentionally empty: RenderLoop_Idle reads Globals.TargetFPS live every iteration.
        }

        /// <summary>
        /// Adds an "FPS Limit" submenu to the View menu (dynamically, not via the Designer) with
        /// 30/60/120/144/240/Unlimited options. Selecting one updates Globals.TargetFPS, which
        /// RenderLoop_Idle reads directly on its next iteration. The choice is written straight
        /// to Globals.BackupConfigs/disk here (same pattern OptionsForm already uses elsewhere in
        /// this file) rather than waiting for the Options dialog, since there's no dedicated UI
        /// for it there.
        /// </summary>
        private ToolStripMenuItem toolStripMenuItemFpsLimit;
        private void BuildFpsLimitMenu()
        {
            try
            {
                var fpsMenu = toolStripMenuItemFpsLimit = new ToolStripMenuItem("FPS Limit");

                int[] limits = new int[] { 30, 60, 120, 144, 240, 0 };
                foreach (int v in limits)
                {
                    string text = v == 0 ? "Unlimited" : v + " fps";
                    var item = new ToolStripMenuItem(text);
                    item.Tag = v;
                    item.Checked = Globals.TargetFPS == v;
                    ToolStripMenuItem captured = item;
                    item.Click += delegate (object s, EventArgs ev)
                    {
                        int val = (int)captured.Tag;
                        Globals.TargetFPS = val;
                        foreach (ToolStripMenuItem x in fpsMenu.DropDownItems)
                        {
                            x.Checked = ReferenceEquals(x, captured);
                        }
                        try
                        {
                            if (Globals.BackupConfigs != null)
                            {
                                Globals.BackupConfigs.TargetFPS = val;
                                Re4QuadExtremeEditor.src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs);
                            }
                        }
                        catch { }
                    };
                    fpsMenu.DropDownItems.Add(item);
                }

                fpsMenu.Visible = false; // hidden on request (kept, not deleted)
                toolStripMenuItemView.DropDownItems.Add(fpsMenu);
            }
            catch { }
        }

        // WM_ENTERMENULOOP/WM_EXITMENULOOP arrive at every Form's WndProc via the normal managed
        // message loop - no P/Invoke needed to observe them, unlike the GetForegroundWindow-based
        // MenuPopupIsActive() this intentionally replaces (see the comment above its removed call
        // site). Used only to drop the render loop to ~30fps while a menu's modal loop is open
        // (see RenderLoop_Idle), so GL rendering doesn't compete with menu navigation.
        protected override void WndProc(ref Message m)
        {
            const int WM_ENTERMENULOOP = 0x0211;
            const int WM_EXITMENULOOP = 0x0212;

            if (m.Msg == WM_ENTERMENULOOP)
            {
                uiMenuActive = true;
            }
            else if (m.Msg == WM_EXITMENULOOP)
            {
                uiMenuActive = false;
                if (glControl != null && !glControl.IsDisposed) glControl.Invalidate();
            }

            base.WndProc(ref m);
        }

        /// <summary>
        /// Per-frame, dt-scaled camera update - replaces the fixed-10ms-tick WASD movement that
        /// used to run in updateWASDControls (myTimer.Tick), plus applies any FLY-mode mouselook
        /// rotation accumulated in pendingLookDX/Y since the last frame (see GlControl_MouseMove).
        /// </summary>
        private void UpdateCameraPerFrame(double dtSeconds)
        {
            if (!isControlDown && camera.CamMode == Camera.CameraMode.FLY)
            {
                // Camera flight speed is measured in world units per second at 100%.
                const float unitsPerSecondAt1x = 40f;
                float step = unitsPerSecondAt1x * camera.CamSpeedMultiplier * camera.CamExtraSpeed * (float)dtSeconds;

                bool moved = false;
                if (isWDown) { camera.MoveFront(step); moved = true; }
                if (isSDown) { camera.MoveBack(step); moved = true; }
                if (isDDown) { camera.MoveRight(step); moved = true; }
                if (isADown) { camera.MoveLeft(step); moved = true; }
                if (isShiftDown && isArrowDownDown) { camera.MoveDownCam(step); moved = true; }
                if (isSpaceDown) { camera.MoveUpCam(step); moved = true; }

                if (moved || isMouseMove)
                {
                    camMtx = camera.GetViewMatrix();
                }
            }

            if (pendingLookDX != 0f || pendingLookDY != 0f)
            {
                camera.ApplyLookDelta(pendingLookDX, pendingLookDY);
                pendingLookDX = 0f;
                pendingLookDY = 0f;
                camMtx = camera.GetViewMatrix();
            }
        }

        #endregion

        // movimentação da camera
        // Used only by GlControl_MouseMove's FLY-mode (no Ctrl) mouselook accumulation path -
        // tracks the mouse position from the previous MouseMove so each new event can compute a
        // raw delta to add into pendingLookDX/Y. Starts at an invalid sentinel so the first
        // MouseMove after MouseDown doesn't diff against a stale position; MouseDown resets it
        // to the actual starting position before any accumulation occurs.
        Point lastRotateMousePos = new Point(int.MinValue, int.MinValue);
        bool isShiftDown = false, isControlDown = false, isSpaceDown = false, isArrowDownDown = false;
        bool isMouseDown = false, isMouseMove = false;
        bool isWDown = false, isSDown = false, isADown = false, isDDown = false;

        // Which mouse button drives camera/gizmo movement vs. object selection is
        // swappable via Options -> "Select with Left Click": normally Left = camera/gizmo,
        // Right = select object; when the option is on, the two are swapped entirely
        // (Right = camera/gizmo, Left = select object). Every place in this file that used
        // to check MouseButtons.Left/Right directly for these two roles now goes through
        // these two properties instead, so the swap only needs to live in one place.
        private static MouseButtons CameraMouseButton => Globals.SelectWithLeftClick ? MouseButtons.Right : MouseButtons.Left;
        private static MouseButtons SelectMouseButton => Globals.SelectWithLeftClick ? MouseButtons.Left : MouseButtons.Right;
        #endregion

        #region Blender Mode translate gizmo
        /// <summary>
        /// Which tool the "VIEW / MOVE / Rotation / Scale" dropdown is set to. Only MOVE is
        /// implemented so far - VIEW is the normal camera-look behavior (also the only option
        /// available in Re4Quad Mode); Rotation/Scale are placeholders until their gizmos exist.
        /// </summary>
        private enum BlenderTool
        {
            View = 0,
            Move = 1,
            Rotation = 2,
            Scale = 3,
        }

        private BlenderTool currentBlenderTool = BlenderTool.View;

        readonly GizmoTool gizmoTool = new GizmoTool();
        Gizmo.GizmoAxis hoveredGizmoAxis = Gizmo.GizmoAxis.None;

        // Left-side vertical tool panel (View/Move/Rotation/Scale) was removed per user request -
        // orientationControl.GizmoModeComboBox (OrientationControl, above the Local/Global combo) is
        // the only UI for switching currentBlenderTool - see SetBlenderTool.

        // Global/Local orientation toggle now lives inside the two Advertising controls'
        // comboBoxOrientation (see SetBlenderTool) instead of a floating panel over the 3D view.
        #endregion

        // Property que fica no PropertyGrid quando não tem nada selecionado;
        readonly NoneProperty none = new NoneProperty();

        // define se esta com o PropertyGrid selecionado;
        bool InPropertyGrid = false;


        UpdateMethods updateMethods;



        private readonly Re4QuadExtremeEditor.src.SplashScreenConteiner loadingScreen;

        public MainForm() : this(null) { }

        public MainForm(Re4QuadExtremeEditor.src.SplashScreenConteiner loadingScreen)
        {
            this.loadingScreen = loadingScreen;
            Utils.PreloadConfigsForFonts(); // LangID must be known before InitializeComponent builds the fonts
            InitializeComponent();
            propertyGridObjs.SelectedItemWithFocusBackColor = DarkMode.AccentColor;
            propertyGridObjs.SelectedItemWithFocusForeColor = Globals.DarkMode ? Color.White : Color.Black;
            treeViewObjs.SelectedNodeBackColor = DarkMode.AccentColor;

            propertyGridObjs.SelectedObjectsChanged += PropertyGridObjs_SelectedObjectsChanged;

            DataBase.SelectedNodes = treeViewObjs.SelectedNodes; // vinculo de referencia entra as listas

            // Native scrollbar theme: applied once here directly for treeViewObjs
            // (its native scrollbar HWND exists as soon as the control itself does,
            // unlike PropertyGrid's - see the Shown fallback below and the retry in
            // PropertyGridObjs_SelectedObjectsChanged for that one).
            DarkMode.RefreshNativeScrollbar(treeViewObjs);
            this.Shown += (s, e) =>
            {
                DarkMode.RefreshNativeScrollbar(treeViewObjs);
                DarkMode.RefreshNativeScrollbar(propertyGridObjs);
            };

            camera.getSelectedObject = getSelectedObject;

            // Fixes the "everything breaks apart into weird shapes the farther I go" bug: two
            // separate causes were stacked on top of each other.
            // 1) GraphicsMode.Default doesn't guarantee a 24-bit depth buffer - it can fall back
            //    to 16-bit depending on the driver, which runs out of precision fast. Requesting
            //    24-bit depth explicitly (color=32bpp, depth=24, stencil=0, samples=0 - same as
            //    before, just with depth pinned) gives the depth test far more room to work with.
            // 2) Even with 24-bit depth, a near/far ratio of 0.01 / 1,000,000 (100 million to 1)
            //    is still too extreme for a standard (non-logarithmic) depth buffer - depth
            //    precision is distributed logarithmically, so almost all of it gets spent on the
            //    first few units near the camera and there's nothing left for distant objects,
            //    which is exactly why things look fine up close and fall apart far away. The near
            //    plane is raised from 0.01 to 1.0 in ReturnNewProjMatrix (below) - far stays at
            //    1,000,000 so nothing gets clipped, only the ratio improves (1,000,000:1 instead
            //    of 100,000,000:1), which is a ~100x improvement in usable depth precision.
            glControl = new OpenTK.GLControl(new OpenTK.Graphics.GraphicsMode(32, 24, 0, 0));
            glControl.Dock = DockStyle.Fill;
            glControl.Name = "glControl";
            glControl.TabIndex = 999;
            glControl.TabStop = false;
            glControl.Paint += GlControl_Paint;
            glControl.Load += GlControl_Load;
            glControl.PreviewKeyDown += (s, e) => { if (e.KeyCode == Keys.Down) e.IsInputKey = true; }; // or it would move the focus
            glControl.KeyDown += GlControl_KeyDown;
            glControl.KeyUp += GlControl_KeyUp;
            glControl.Leave += GlControl_Leave;
            glControl.MouseWheel += GlControl_MouseWheel;
            glControl.MouseMove += GlControl_MouseMove;
            glControl.MouseDown += GlControl_MouseDown;
            glControl.MouseUp += GlControl_MouseUp;
            glControl.MouseLeave += GlControl_MouseLeave;
            glControl.MouseCaptureChanged += (sender, args) =>
            {
                if (!glControl.Capture) CancelViewportBox();
            };
            glControl.Resize += GlControl_Resize;
            panelGL.Controls.Add(glControl);

            BuildFpsLimitMenu();

            cameraMove = new CameraMoveControl(ref camera, updateGL, UpdateCameraMatrix);
            cameraMove.FovTargetSetter = SetFovTarget;
            cameraMove.CameraViewRotateHandler = RotateCameraViewTarget;
            cameraMove.CameraViewRotateReset = delegate { camViewRotate_ResetMouse = true; };
            cameraMove.InitFov(Globals.FOV);
            cameraMove.Location = new Point(panelControls.Width - cameraMove.Width, 0);
            cameraMove.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            cameraMove.Name = "cameraMove";
            cameraMove.TabIndex = 998;
            cameraMove.TabStop = false;
            

            objectMove = new ObjectMoveControl(ref camera, updateGL, UpdateCameraMatrix, UpdatePropertyGrid);
            objectMove.Location = new Point(0, 0);
            objectMove.Anchor = AnchorStyles.Right | AnchorStyles.Bottom | AnchorStyles.Left;
            objectMove.Name = "objectMove";
            objectMove.TabIndex = 995;
            objectMove.TabStop = false;
           

            // Local/Global orientation selector, fixed left of cameraMove - replaces the old
            // floating panelGizmoOrientation over the 3D view, and later the two differently
            // sized Advertising1Control/Advertising2Control leftover ad-banner controls that
            // hosted this same combo box with a width-based show/hide switch between them. One
            // control, one fixed spot (immediately left of cameraMove), no switching.
            UndoManager.FilesSnapshotHook = CreateFilesSnapshot;
            UndoManager.FilesRestoreHook = RestoreFilesSnapshot;
            UndoManager.RestoreUiHook = RestoreUndoWithTree;
            UndoManager.AfterStateRestoreHook = AfterUndoStateRestore;
            orientationControl = new OrientationControl();
            // Gizmo bar: a dedicated full-width row on top of panelControls (Gizmo Mode +
            // Transform Orientation only). panelControls grows by the bar's height, keeping its
            // bottom edge in place (ApplyPanelSideLayout re-derives the exact position from the
            // new height), and the Move/Camera pads below shift down by the same amount.
            const int gizmoBarHeight = OrientationControl.BarHeight;
            panelControls.MinimumSize = new Size(panelControls.MinimumSize.Width, panelControls.MinimumSize.Height + gizmoBarHeight);
            panelControls.Height += gizmoBarHeight;
            panelControls.Top -= gizmoBarHeight;
            // the FOV slider moved to the menu bar and left an empty strip under both pads
            int spare = cameraMove.Height - objectMove.Height;
            if (spare > 0)
            {
                cameraMove.Height -= spare;
                panelControls.Height -= spare;
                panelControls.Top += spare;
            }
            cameraMove.Location = new Point(panelControls.Width - cameraMove.Width, gizmoBarHeight);
            objectMove.Location = new Point(0, gizmoBarHeight);
            orientationControl.Location = new Point(0, 0);
            orientationControl.Size = new Size(panelControls.Width, gizmoBarHeight);
            orientationControl.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            orientationControl.Name = "orientationControl";
            orientationControl.TabIndex = 996;
            orientationControl.TabStop = false;

            orientationControl.OrientationComboBox.SelectedIndex = 0; // Local
            orientationControl.OrientationComboBox.SelectedIndexChanged += OrientationComboBox_SelectedIndexChanged;
            orientationControl.AutoSizeCheckBox.CheckedChanged += (_sender, _args) => { gizmoTool.Gizmo.SetDistanceScaling(orientationControl.AutoSizeCheckBox.Checked); updateGL(); };
            orientationControl.GizmoModeComboBox.SelectedIndexChanged += GizmoModeComboBox_SelectedIndexChanged;

            panelControls.Controls.Add(cameraMove);
            panelControls.Controls.Add(orientationControl);
            panelControls.Controls.Add(objectMove);


            KeyPreview = true;

            // See the "Render loop" region above - a single Application.Idle-driven loop now
            // handles both WASD/mouselook camera updates and redraws, replacing the previous
            // myTimer (10ms WASD tick) + renderTimer (16ms WinForms Timer redraw) pair. There's
            // no separate "armed/disarmed" state to manage here anymore: UpdateCameraPerFrame
            // checks the isWDown/isSDown/etc flags every single frame regardless, the same way
            // myTimer.Tick used to fire every 10ms regardless of whether a key was actually held.
            StartRenderLoop();

            camMtx = camera.GetViewMatrix();
            ProjMatrix = ReturnNewProjMatrix();

            // toda os metodos listados abaixos, tem que seguir a sequencia abaixo, se não dara erro.

            Lang.StartAttributeTexts();
            Lang.StartTexts();

            Utils.StartLoadLangList();

            Utils.StartLoadConfigs();

            // Must run only after StartLoadConfigs has populated Globals.PanelSide from the
            // saved config - calling this any earlier (e.g. at the top of the constructor)
            // would always see the compiled-in default (Left) instead of what the user last
            // saved.
            ApplyPanelSideLayout();

            splitContainer1.MouseUp += (s, e) => RememberTreePanelWidth();
            splitContainer1.SizeChanged += (s, e) => KeepTreePanelWidth();
            // an enemy file was replaced (a mod was installed) while the program was open
            Activated += (s, e) =>
            {
                if (!startupShown || !Re4QuadExtremeEditor.src.Class.EmArchive.AnyReplaced()) return;
                glControl.MakeCurrent();
                Re4QuadExtremeEditor.src.Class.EmModels.Clear();
                glControl.Invalidate();
            };
            Utils.StartLoadRoomInfoList();
            Utils.StartLoadObjsInfoLists();
            Utils.StartLoadPromptMessageList();
            Utils.StartLoadLangFile();
            Utils.StartSetTextTranslationLists();

            // Splash screen runs on its own separate STA thread (see SplashScreen.cs) and
            // was created before any translation file was loaded, so its labelStatus/labelBy
            // text (set from Lang.GetText at InitializeComponent time) came back "" for anyone
            // using an external translation - same root cause as MainForm's own
            // StartUpdateTranslation below, just on a form with no refresh method of its own.
            // Marshals across via SplashScreenConteiner.UpdateTranslation (Invoke-based, same
            // pattern as Close/ReleasedToClose).
            loadingScreen?.UpdateTranslation?.Invoke();

            if (Globals.DarkMode)
                Re4QuadExtremeEditor.src.Forms.OptionsForm.ApplyDarkMode(new System.Collections.Generic.List<Form> { this });
            else
                Re4QuadExtremeEditor.src.Forms.OptionsForm.ApplyLightMode(new System.Collections.Generic.List<Form> { this });

            toolStripMenuItemBadLocks.Available = SldPreview.SaveAllExclusionUnlocked; // not in StartUpdateTranslation: that one does not run for the internal language
            Utils.StartEnemyExtraSegmentList();
            Utils.StartSetListBoxsProperty();
            Utils.StartSetListBoxsPropertybjsInfoLists();
            Utils.StartCreateNodes();
            Utils.StartExtraGroup();
            treeViewObjs.Nodes.Add(DataBase.NodeESL);
            treeViewObjs.Nodes.Add(DataBase.NodeETS);
            treeViewObjs.Nodes.Add(DataBase.NodeITA);
            treeViewObjs.Nodes.Add(DataBase.NodeAEV);
            treeViewObjs.Nodes.Add(DataBase.NodeEXTRAS);
            treeViewObjs.Nodes.Add(DataBase.NodeDSE);
            treeViewObjs.Nodes.Add(DataBase.NodeCAM);
            treeViewObjs.Nodes.Add(DataBase.NodeCAM_Zone);
            treeViewObjs.Nodes.Add(DataBase.NodeFSE);
            treeViewObjs.Nodes.Add(DataBase.NodeSAR);
            treeViewObjs.Nodes.Add(DataBase.NodeEAR);
            treeViewObjs.Nodes.Add(DataBase.NodeEMI);
            treeViewObjs.Nodes.Add(DataBase.NodeSHD);
            treeViewObjs.Nodes.Add(DataBase.NodeBLKConnect);
            treeViewObjs.Nodes.Add(DataBase.NodeBLKArea);
            treeViewObjs.Nodes.Add(DataBase.NodeBLKVolume);
            treeViewObjs.Nodes.Add(DataBase.NodeSAT);
            treeViewObjs.Nodes.Add(DataBase.NodeEAT);
            InitShdBlkMenus();
            InitCompressLfsMenu();
            InitCollisionMenus();
            InitOsdMenus();
            InitSldMenus();
            InitCamMenus();
            new Re4QuadExtremeEditor.src.Controls.PropertyGridHexDecimal(propertyGridObjs, action =>
            {
                using (UndoManager.TrackSelected()) action();
                propertyGridObjs_PropertyValueChanged(propertyGridObjs, null);
            });
            InitCamButtons();
            InitCamLink();
            toolStripMenuItemEffPlayback = InsertMenuItemAfter(toolStripMenuItemAnimateEff, "toolStripMenuItemEffPlayback", eLang.toolStripMenuItemEffPlayback, toolStripMenuItemEffPlayback_Click);
            InitAnmMenus();
            InitMdtMenus();
            InitSmdMenus();
            InitShowScaleEnemyMenu();
            InitEnemyAnimationMenu();
            InitLinkedEntries();
            InitEditStatus();
            InitSnakeEnemySearch();
            InitTreeMenu();
            InitRoomTools();
            // after the menus and nodes above exist: a loaded language file sets the texts of all of them
            if (Lang.LoadedTranslation) 
            { 
                StartUpdateTranslation();
                cameraMove.StartUpdateTranslation();
                objectMove.StartUpdateTranslation();
            
                // The translated texts were assigned after DarkMode/ArabicFont ran above, so re-apply the Arabic font now.
                Re4QuadExtremeEditor.src.ArabicFont.ApplyToControl(this);
            }
            propertyGridObjs.SelectedObject = none; // not before the language file: the grid keeps the names it read first
            FixMenuStripOverlap();
            Re4QuadExtremeEditor.src.Class.ShortcutManager.Initialize(menuStripMenu); // customizable shortcuts (after every menu item exists)
            Re4QuadExtremeEditor.src.Class.ShortcutManager.Changed += RefreshShortcutHints;
            Re4QuadExtremeEditor.src.Class.Re4Lit.LitSceneBuilder.CameraPoseProvider = GetCameraPoseForLit;
            RefreshShortcutHints();
            InitMenusStayOpen();
            treeViewObjs.Nodes.Add(DataBase.NodeAVL);
            treeViewObjs.Nodes.Add(DataBase.NodeSMX);
            treeViewObjs.Nodes.Add(DataBase.NodeRTP);
            treeViewObjs.Nodes.Add(DataBase.NodeESE);
            treeViewObjs.Nodes.Add(DataBase.NodeLIT_Groups);
            treeViewObjs.Nodes.Add(DataBase.NodeLIT_Entrys);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table0);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table1);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table2);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table3);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table4);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table6);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table7_Effect_0);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table8_Effect_1);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_EffectEntry);
            treeViewObjs.Nodes.Add(DataBase.NodeEFF_Table9);
            // every file type is in the tree only now
            allTreeGroups = treeViewObjs.Nodes.Cast<TreeNode>().ToArray();
            ApplyEditMapModeUI();
            MenuOrder.Register("Open", toolStripMenuItemOpen.DropDownItems);
            MenuOrder.Register("Save", toolStripMenuItemSave.DropDownItems);
            MenuOrder.Register("SaveAs", toolStripMenuItemSaveAs.DropDownItems);
            MenuOrder.Register("Clear", toolStripMenuItemClear.DropDownItems);

            updateMethods = new UpdateMethods();
            updateMethods.UpdateGL = updateGL;
            updateMethods.UpdatePropertyGrid = UpdatePropertyGrid;
            updateMethods.SelectCamKeyframe = SelectCamKeyframe;
            updateMethods.UpdateTreeViewObjs = UpdateTreeViewObjs;
            updateMethods.UpdateMoveObjSelection = objectMove.UpdateSelection;
            updateMethods.UpdateOrbitCamera = UpdateOrbitCameraOnPropertyChange;

            //apenas para testes
            //src.JSON.LangFile.writeLangFile("SourceLang.json");
            //int finish = 0;
        }

        /// <summary>
        /// No longer does anything - its entire purpose used to be switching/repositioning the
        /// two differently sized Advertising1Control/Advertising2Control instances depending on
        /// available width (see OrientationControl's doc comment). OrientationControl is a
        /// single control at a fixed position, so there's nothing left to resize here. Kept as an
        /// empty method rather than removed, since MainForm.Designer.cs still wires
        /// panelControls.Resize to it.
        /// </summary>
        private void panelControls_Resize(object sender, EventArgs e)
        {
        }

        private IObject3D getSelectedObject()
        {
            if (DataBase.LastSelectNode is Object3D node)
            {
                return node;
            }
            return null;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            UpdateChecker.CheckForUpdatesAsync(this);

            ApplyPropertySearchBarTheme();

            // ApplyPanelSideLayout's very first call happens mid-constructor (see the comment
            // there), before this form has actually been shown and taken its final on-screen
            // size - splitContainer1.Width at that point isn't guaranteed to match what it'll
            // actually be once the window is real. That made whichever side the user's saved
            // config started on end up with a Tree/PropertyGrid width computed from that
            // not-yet-final size, while switching sides later (after the form had settled)
            // computed it correctly. Forcing a recompute on Shown (after the form's first real
            // paint, so its size is definitely final - more certain than Load, which can still
            // fire slightly before final layout settles) fixes the side that happened to load
            // first without touching the one that was already being recomputed correctly on
            // every later switch.
            this.Shown += (s, e2) =>
            {
                appliedLayoutSide = null;
                ApplyPanelSideLayout();

                RestoreShowOptionsState();
                RestoreViewportControls();
                SetBlenderTool(BlenderTool.Move); // always the start, the last mode is not remembered
                CheckModOptionsAtStartup();
                startupShown = true;
                QueueSessionRestore();
            };

            if (!Globals.WelcomeShown)
            {
                using (Re4QuadExtremeEditor.src.Forms.WelcomeWizardForm wizard = new Re4QuadExtremeEditor.src.Forms.WelcomeWizardForm(IsViewOptionOn))
                {
                    // GlControl_Load runs before this (children load first), so the models were already loaded
                    // with the folders of the default config
                    bool modelsAlreadyLoaded = glResourcesLoaded;
                    wizard.ShowDialog(this);
                    if (IsHandleCreated) BeginInvoke(new Action(() => ApplyWizard(wizard, modelsAlreadyLoaded)));
                }
            }
        }

        #region GlControl Events

        private Matrix4 ReturnNewProjMatrix() 
        {
            // Near raised from 0.01 to 1f - far stays at 1,000,000 (nothing gets clipped/hidden,
            // draw distance is unchanged) but the near/far ratio drops from 100,000,000:1 to
            // 1,000,000:1, which is what actually fixes the far-distance z-fighting/breakup (see
            // the GraphicsMode comment above glControl's constructor for the full explanation).
            return Matrix4.CreatePerspectiveFieldOfView(Globals.FOV * ((float)Math.PI / 180.0f), (float)glControl.Width / (float)glControl.Height, 1f, 1000000f); //10000f
        }

        private void GlControl_Resize(object sender, EventArgs e)
        {            
            glControl.Context.Update(glControl.WindowInfo);
            GL.Viewport(0, 0, glControl.Width, glControl.Height);
            ProjMatrix = ReturnNewProjMatrix();
            glControl.Invalidate(); 
        }

        private void splitContainer1_SplitterMoving(object sender, SplitterCancelEventArgs e)
        {
            glControl.Invalidate();
        }

        private void GlControl_MouseLeave(object sender, EventArgs e)
        {
            camera.resetMouseStuff();
            isMouseDown = false;
            isMouseMove = false;
        }

        private void GlControl_MouseUp(object sender, MouseEventArgs e)
        {
            if (PartBoxUp(e) || FinishViewportBox(e)) return;
            if (e.Button == CameraMouseButton)
            {
                if (gizmoTool.IsDragging)
                {
                    EndGizmoDrag();
                    glControl.Invalidate();
                    return;
                }

                camera.resetMouseStuff();
                isMouseDown = false;
                isMouseMove = false;
                camera.SaveCameraPosition();
            }    
        }

        private void GlControl_MouseDown(object sender, MouseEventArgs e)
        {
            if (viewportBoxButton != MouseButtons.None || PartMouseDown(e)) return;
            if (e.Button == CameraMouseButton)
            {
                if (TryStartGizmoDrag(e.X, e.Y))
                {
                    glControl.Invalidate();
                    return;
                }

                camera.resetMouseStuff();
                lastRotateMousePos = e.Location;
                pendingLookDX = 0f;
                pendingLookDY = 0f;
                isMouseDown = true;
                isMouseMove = true;
                camera.SaveCameraPosition();
            }       
            if (e.Button == SelectMouseButton && !isMouseDown && !gizmoTool.IsDragging)
            {
                viewportBoxButton = e.Button;
                viewportBoxStart = viewportBoxEnd = e.Location;
                glControl.Capture = true;
            }
        }

        /// <summary>
        /// Toggles the first-person "Enter Camera View" preview on the first selected CAM
        /// keyframe node (E shortcut). Mirrors the reference NewAge project's
        /// ToggleEnterCamView: this only flips TheRender.CameraViewState, which
        /// TheRender.Render itself reads every frame to swap in the camera's own eye/target/FOV
        /// via Matrix4.LookAt (see CameraViewState's own doc comment in TheRender.cs) - nothing
        /// here touches the free editor camera, the Gizmo, or the PropertyGrid, so there is
        /// nothing to keep in sync: leaving this on and editing the CAM object's Pos/Target or
        /// FOV from the PropertyGrid or Gizmo updates the preview automatically next frame, since
        /// TheRender.Render re-reads the object's current data every single frame rather than a
        /// value cached at entry.
        /// </summary>
        private void ToggleEnterCamView(bool explain = false)
        {
            Object3D selectedCam = SelectedCamNode();
            if (selectedCam == null)
            {
                if (TheRender.CameraViewState.Enabled) { LeaveCamView(); }
                else if (explain) { MessageBox.Show(Lang.GetText(eLang.CamViewNeeds), "CAM", MessageBoxButtons.OK, MessageBoxIcon.Information); }
                return;
            }

            if (TheRender.CameraViewState.Enabled
              && (CamPlayer.Playing || TheRender.CameraViewState.NodeId == selectedCam.ObjLineRef))
            {
                LeaveCamView();
                return;
            }

            TheRender.CameraViewState.Enabled = true;
            TheRender.CameraViewState.NodeId = selectedCam.ObjLineRef;
            glControl.Invalidate();
        }

        /// <summary>
        /// The H shortcut: toggles DataBase.HiddenNodes for every currently selected tree node.
        /// Each selected node is toggled independently (hidden ones become visible, visible ones
        /// become hidden) rather than forcing them all to one state, so pressing H again on a
        /// mixed selection un-hides exactly the ones it just hid. No-op if nothing is selected.
        /// </summary>
        private void ToggleHideSelectedNodes()
        {
            if (DataBase.SelectedNodes == null || DataBase.SelectedNodes.Count == 0)
            {
                return;
            }

            bool smxChanged = false;
            foreach (TreeNode n in DataBase.SelectedNodes.Values)
            {
                int hash = n.GetHashCode();
                if (n.Parent == DataBase.NodeSMX) smxChanged = true;
                if (DataBase.HiddenNodes.ContainsKey(hash))
                {
                    DataBase.HiddenNodes.Remove(hash);
                }
                else
                {
                    DataBase.HiddenNodes.Add(hash, n);
                }
            }

            // AltForeColor (read by treeViewObjs' OnDrawNode) now reflects the new hidden state,
            // but the tree only repaints on its own triggers - force it now, same as every
            // toolStripMenuItemHideXxx (the per-category Hide ESL/Hide ETS/etc. toggles) already
            // does right after flipping Globals.RenderXxx.
            treeViewObjs.Refresh();
            if (smxChanged) FileManager.ApplySmxToRoom();   // a hidden SMX record stops acting on the room
            glControl.Invalidate();                          // Show In Game (LIT / EFF) re-reads the hidden state on the next frame
        }

        /// <summary>
        /// The Ctrl+H shortcut: really hides/disables the selected objects inside the game by
        /// flipping a data byte, instead of only hiding them in the editor like plain H.
        ///  - ESL: "Is Enable" (byte 0x00): 00 &lt;-&gt; 01 and 40 &lt;-&gt; 41.
        ///  - AEV: "Active Type" (byte 0x34): 00 &lt;-&gt; 01 and 02 &lt;-&gt; 03.
        /// Any other value, or any other file type, is left untouched.
        /// </summary>
        private void ToggleLiteralHideSelectedNodes()
        {
            if (DataBase.SelectedNodes == null || DataBase.SelectedNodes.Count == 0)
            {
                return;
            }

            bool changed = false;

            foreach (TreeNode n in DataBase.SelectedNodes.Values)
            {
                if (!(n is Object3D obj))
                {
                    continue;
                }

                if (obj.Group == GroupType.ESL && DataBase.FileESL != null
                    && DataBase.FileESL.Lines.TryGetValue(obj.ObjLineRef, out byte[] eslLine))
                {
                    byte v = eslLine[0x00];
                    if (v == 0x00 || v == 0x01 || v == 0x40 || v == 0x41)
                    {
                        eslLine[0x00] = (byte)(v ^ 0x01);
                        changed = true;
                    }
                }
                else if (obj.Group == GroupType.AEV && DataBase.FileAEV != null
                    && DataBase.FileAEV.Lines.TryGetValue(obj.ObjLineRef, out byte[] aevLine))
                {
                    byte v = aevLine[0x34];
                    if (v <= 0x03)
                    {
                        aevLine[0x34] = (byte)(v ^ 0x01);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                // Tree colors (disabled enemies) and the PropertyGrid both read these bytes.
                treeViewObjs.Refresh();
                UpdatePropertyGrid();
            }
        }

        /// <summary>
        /// Redirected target for CameraMoveControl's strafe pad (pictureBoxMoveCamStrafe) while
        /// Camera View (E) is active - see cameraMove.CameraViewRotateHandler wiring. Rotates the
        /// previewed CAM keyframe's own look direction (its Target point, orbited around its own
        /// Position/eye) instead of the free editor camera, since that free camera isn't what's
        /// actually being shown on screen right now (TheRender.Render swaps in the CAM object's
        /// own eye/target/FOV for the whole frame - see CameraViewState's doc comment).
        ///
        /// Math mirrors Camera.updateCameraMatrixWithMouse_FLY exactly (same 0.2 sensitivity,
        /// same delta-from-last-position convention, same invert handling) so this pad feels
        /// identical to how it already drives the free camera - the only difference is the
        /// yaw/pitch angles are derived from (and written back into) the CAM object's own
        /// eye->target vector instead of Camera's internal _yaw/_pitch fields.
        /// </summary>
        private bool camViewRotate_ResetMouse = true;
        private int camViewRotate_LastMouseX;
        private int camViewRotate_LastMouseY;

        private bool RotateCameraViewTarget(int mouseX, int mouseY, bool invert)
        {
            if (!TheRender.CameraViewState.Enabled)
            {
                return false;
            }
            if (CamPlayer.Playing) { return true; } // the animation holds the camera

            if (camViewRotate_ResetMouse)
            {
                camViewRotate_LastMouseX = mouseX;
                camViewRotate_LastMouseY = mouseY;
                camViewRotate_ResetMouse = false;
                return true;
            }

            int deltaX = mouseX - camViewRotate_LastMouseX;
            int deltaY = mouseY - camViewRotate_LastMouseY;
            camViewRotate_LastMouseX = mouseX;
            camViewRotate_LastMouseY = mouseY;

            if (invert)
            {
                deltaX = -deltaX;
                deltaY = -deltaY;
            }

            if (DataBase.NodeCAM?.MethodsForGL == null || DataBase.NodeCAM?.PropertyMethods == null)
            {
                return true;
            }

            ushort id = TheRender.CameraViewState.NodeId;
            if (!DataBase.NodeCAM.MethodsForGL.GetHasData(id))
            {
                return true;
            }

            Vector3 eye = DataBase.NodeCAM.MethodsForGL.GetCameraPosition(id);
            Vector3 target = DataBase.NodeCAM.MethodsForGL.GetCameraTarget(id);
            Vector3 direction = target - eye;
            float distance = direction.Length;
            if (distance < 0.0001f)
            {
                distance = 1f;
                direction = Vector3.UnitX;
            }
            else
            {
                direction = direction / distance;
            }

            // Same yaw/pitch-from-direction convention used everywhere else CAM look direction
            // is read (Camera.JumpToExactLookAt and TheRender.CamShape both use this exact formula).
            float yaw = (float)Math.Atan2(direction.Z, direction.X);
            float pitch = (float)Math.Asin(Math.Max(-1f, Math.Min(1f, direction.Y)));

            const float sensitivity = 0.2f;
            yaw += MathHelper.DegreesToRadians(deltaX * sensitivity);
            pitch -= MathHelper.DegreesToRadians(deltaY * sensitivity); // reversed, matches Camera's own Y convention

            const float pitchLimit = 89f * (float)Math.PI / 180f;
            if (pitch > pitchLimit) pitch = pitchLimit;
            if (pitch < -pitchLimit) pitch = -pitchLimit;

            Vector3 newDirection = new Vector3(
                (float)(Math.Cos(pitch) * Math.Cos(yaw)),
                (float)Math.Sin(pitch),
                (float)(Math.Cos(pitch) * Math.Sin(yaw)));

            Vector3 newTarget = eye + newDirection * distance;
            Vector3 newTargetRaw = newTarget * 100f;

            NewAge_CAM_Methods methods = DataBase.NodeCAM.PropertyMethods;
            methods.SetTargetX(id, newTargetRaw.X);
            methods.SetTargetY(id, newTargetRaw.Y);
            methods.SetTargetZ(id, newTargetRaw.Z);

            propertyGridObjs.Refresh();
            glControl.Invalidate();
            return true;
        }

        /// <summary>Puts the gizmo on the selection for this view. False when nothing is selected or the tool does not fit it.</summary>
        private bool PrepareGizmo()
        {
            if (gizmoDisabledAfterError || currentBlenderTool == BlenderTool.View || TheRender.CameraViewState.ActiveThisFrame) return false;
            return gizmoTool.Prepare(CurrentGizmoMode(), camMtx, ProjMatrix, glControl.Width, glControl.Height);
        }

        private bool TryStartGizmoDrag(int mx, int my)
        {
            try { return PrepareGizmo() && (gizmoTool.Begin(mx, my) || gizmoTool.BeginFaceCorner(mx, my)); }
            catch (MapException ex) { MapMessage(ex.Message, MessageBoxIcon.Warning); return false; }
            catch (Exception ex) { DisableGizmoAfterError(ex); return false; }
        }

        private void UpdateGizmoDrag(int mx, int my)
        {
            // the orbit camera follows in EndGizmoDrag: moving the view now would pull the object away from the mouse
            try { gizmoTool.Update(mx, my, (ModifierKeys & Keys.Shift) != 0); }
            catch (Exception ex) { DisableGizmoAfterError(ex); }
        }

        private void DisableGizmoAfterError(Exception ex)
        {
            gizmoDisabledAfterError = true;
            EndGizmoDrag();
            try
            {
                string logPath = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "error_log.txt");
                System.IO.File.AppendAllText(logPath,
                    $"---- {DateTime.Now:yyyy-MM-dd HH:mm:ss} ----\nGizmo failed, disabling gizmo for this session: {ex.Message}\n\n{ex.StackTrace}\n\n");
            }
            catch
            {
            }
        }

        private void EndGizmoDrag()
        {
            if (!gizmoTool.IsDragging) return;
            gizmoTool.End();
            if (camera.isOrbitCamera())
            {
                camera.UpdateCameraOrbitOnChangeValue();
                camMtx = camera.GetViewMatrix();
            }
            propertyGridObjs.Refresh(); // slow, so only once the drag is done
        }

        /// <summary>
        /// metodo destinado para a seleção dos objetos no ambiente GL
        /// </summary>
        /// <summary>
        /// The tree list of a number in the blue channel of the picking pass (TheRender.RenderToSelect), null for none.
        /// 0 (black, the room) and 255 (white, the background) cannot be used; 90 and more are parts of an object, see SubSelection.
        /// </summary>
        private static TreeNode PickedList(byte number)
        {
            switch (number)
            {
                case 1: return DataBase.NodeESL;
                case 2: return DataBase.NodeETS;
                case 3: return DataBase.NodeITA;
                case 4: return DataBase.NodeAEV;
                case 5: return DataBase.NodeEXTRAS;
                case 6: return DataBase.NodeEMI;
                case 7: return DataBase.NodeESE;
                case 8: return DataBase.NodeLIT_Entrys;
                case 9: return DataBase.NodeEFF_Table7_Effect_0;
                case 10: return DataBase.NodeEFF_Table8_Effect_1;
                case 11: return DataBase.NodeEFF_EffectEntry;
                case 12: return DataBase.NodeEFF_Table9;
                case 13: return DataBase.NodeFSE;
                case 14: return DataBase.NodeSAR;
                case 15: return DataBase.NodeEAR;
                case 16: return DataBase.NodeDSE;
                case 17: return DataBase.NodeLIT_Groups;
                case 18: return DataBase.NodeAVL;
                case 19: return DataBase.NodeRTP;
                case 20: return DataBase.NodeCAM_Zone;
                case 21: return DataBase.NodeCAM;
                case 22: return DataBase.NodeLeonSpawn;
                case 23: return DataBase.NodeSHD;
                case 24: return DataBase.NodeBLKVolume;
                case 25: return DataBase.NodeSLD;
                case 26: return DataBase.NodeSAT;
                case 27: return DataBase.NodeEAT;
                case 28: return DataBase.NodeSMD;
                case 29: return DataBase.NodeSMX;
                default: return null;
            }
        }

        private void selectObject(int mx, int my)
        {
            bool cycle = (ModifierKeys & Keys.Alt) != 0;
            if (!cycle && SelectFaceCorner(mx, my)) return;
            byte[] pixel = ReadViewportPick(mx, my, cycle);

            //Console.WriteLine("pixel[0]: " + pixel[0]); // lineID
            //Console.WriteLine("pixel[1]: " + pixel[1]); // lineID
            //Console.WriteLine("pixel[2]: " + pixel[2]); // id da lista
            //Console.WriteLine("pixel[3]: " + pixel[3]);

            TreeNode list = DecodePickList(pixel[2], out int corner, out bool badLock, out SubSelection.CamPart camPart);
            if (list != null)
            {
                int index = list.Nodes.IndexOfKey(BitConverter.ToUInt16(pixel, 0).ToString());
                TreeNode selected = index > -1 ? list.Nodes[index] : null;

                if (selected != null)
                {
                    if (selected is Object3D effect && IsEffectPick(effect))
                    {
                        SelectViewportEffect(effect);
                        return;
                    }

                    // The camera body selects both parts. Shift-click does the same on either handle.
                    if (selected is Object3D cameraPosition && cameraPosition.Group == GroupType.CAM &&
                        (camPart == SubSelection.CamPart.None || (ModifierKeys & Keys.Shift) != 0))
                    {
                        SelectWholeCamKeyframe(cameraPosition, isControlDown);
                        return;
                    }

                    bool alreadySelected = DataBase.SelectedNodes.ContainsKey(selected.GetHashCode());
                    if (corner >= 0 && isControlDown && alreadySelected) // another corner of the same zone
                    {
                        SubSelection.SetCorner((Object3D)selected, corner, true);
                        glControl.Invalidate();
                        return;
                    }
                    if (isControlDown) // add ou remove da seleção
                    {
                        // the boxes of cameras that are already chosen stay chosen
                        if (camPart != SubSelection.CamPart.None) ToggleCamPart((Object3D)selected, camPart);
                        else SubSelection.KeepCamParts(() => treeViewObjs.ToSelectMultiNode(selected));
                    }
                    else // seleciona so esse
                    {
                        if (camPart != SubSelection.CamPart.None && selected is Object3D cameraNode)
                        {
                            TreeNode row = CamTreeRow(cameraNode, camPart);
                            treeViewObjs.ToSelectSingleNode(row);
                            row.EnsureVisible();
                        }
                        else
                        {
                            treeViewObjs.ToSelectSingleNode(selected);
                            if (corner >= 0) SubSelection.SetCorner((Object3D)selected, corner, false);
                            else if (badLock) SubSelection.SetBadLock((Object3D)selected);
                            else if (pixel[2] == SubSelection.PickItemZone || pixel[2] == SubSelection.PickEventItemZone) SubSelection.SetItemZone((Object3D)selected);
                        }
                    }

                }
            }
        }

        private void GlControl_MouseMove(object sender, MouseEventArgs e)
        {
            if (PartBoxMove(e)) return;
            if (viewportBoxButton != MouseButtons.None)
            {
                viewportBoxEnd = e.Location;
                glControl.Invalidate();
                return;
            }
            if (gizmoTool.IsDragging)
            {
                UpdateGizmoDrag(e.X, e.Y);
                glControl.Invalidate();
                return;
            }

            if (!isMouseDown && currentBlenderTool != BlenderTool.View)
            {
                Gizmo.GizmoAxis under = Gizmo.GizmoAxis.None;
                try { if (PrepareGizmo()) under = gizmoTool.Gizmo.HitTest(e.X, e.Y); }
                catch (Exception ex) { DisableGizmoAfterError(ex); }
                if (under != hoveredGizmoAxis)
                {
                    hoveredGizmoAxis = under;
                    glControl.Invalidate();
                }
            }

            if (isMouseDown && e.Button == CameraMouseButton)
            {
                if (!isControlDown && camera.CamMode == Camera.CameraMode.FLY)
                {
                    // Accumulate only - applied once per frame in UpdateCameraPerFrame via
                    // Camera.ApplyLookDelta. This is the fix for the stutter-while-turning-and-
                    // walking report: previously this called updateCameraOffsetMatrixWithMouse
                    // (and Invalidate) directly from inside this MouseMove handler, once per raw
                    // WM_MOUSEMOVE message - which flooded heavily while turning, competing with
                    // the render loop/WASD timer for the UI thread's message queue.
                    if (lastRotateMousePos.X != int.MinValue)
                    {
                        pendingLookDX += e.X - lastRotateMousePos.X;
                        pendingLookDY += e.Y - lastRotateMousePos.Y;
                    }
                    lastRotateMousePos = e.Location;
                }
                else
                {
                    // ORBIT / LOOK_DIRECTION / Ctrl-held: unchanged, still applied immediately.
                    // These read mouse-delta state that lives inside Camera itself (lastMouseX/Y,
                    // reset via camera.resetMouseStuff()), so leaving this path as it already was
                    // avoids a wrong first-move jump when switching camera modes mid-drag.
                    camera.updateCameraOffsetMatrixWithMouse(isControlDown, e.X, e.Y);
                    camMtx = camera.GetViewMatrix();
                    glControl.Invalidate();
                }
            }
        }

        private void GlControl_MouseWheel(object sender, MouseEventArgs e)
        {
            // Ctrl + wheel = smooth FOV zoom (pro-editor style), does not move the camera
            if ((ModifierKeys & Keys.Control) != 0)
            {
                SetFovTarget(fovTarget - e.Delta * 0.04f);
                cameraMove.SyncFovDisplay(fovTarget);
                glControl.Invalidate();
                return;
            }
            camera.resetMouseStuff();
            camera.updateCameraMatrixWithScrollWheel((int)(e.Delta * 0.5f));
            camMtx = camera.GetViewMatrix();
            camera.SaveCameraPosition();
            glControl.Invalidate();
        }

        private void GlControl_Leave(object sender, EventArgs e)
        {
            isWDown = false;
            isSDown = false;
            isADown = false;
            isDDown = false;
            isSpaceDown = false;
            isArrowDownDown = false;
            isShiftDown = false;
            isControlDown = false;
            isMouseDown = false;
            isMouseMove = false;

            if (hoveredGizmoAxis != Gizmo.GizmoAxis.None)
            {
                hoveredGizmoAxis = Gizmo.GizmoAxis.None;
                glControl.Invalidate();
            }
        }

        private void GlControl_KeyUp(object sender, KeyEventArgs e)
        {
            isShiftDown = e.Shift;
            isControlDown = e.Control;
            switch (e.KeyCode)
            {
                case Keys.W: isWDown = false; break;
                case Keys.S: isSDown = false; break;
                case Keys.A: isADown = false; break;
                case Keys.D: isDDown = false; break;
                case Keys.Space: isSpaceDown = false; break;
                case Keys.Down: isArrowDownDown = false; break;
            }
            if (isControlDown)
            {
                camera.SaveCameraPosition();
                camera.resetMouseStuff();
            }
        }

        private void GlControl_KeyDown(object sender, KeyEventArgs e)
        {
            isShiftDown = e.Shift;
            isControlDown = e.Control;
            switch (e.KeyCode)
            {
                case Keys.W:
                    isWDown = true;
                    break;
                case Keys.S:
                    isSDown = true;
                    break;
                case Keys.A:
                    isADown = true;
                    break;
                case Keys.D:
                    isDDown = true;
                    break;
                case Keys.Space:
                    isSpaceDown = true;
                    break;
                case Keys.Down: // with Shift: the camera goes down
                    isArrowDownDown = true;
                    break;
            }
            if (isControlDown)
            {
                camera.SaveCameraPosition();
                camera.resetMouseStuff();
            }

        }




        private bool glResourcesLoaded = false;
        private string pendingProjectPathToOpen = null;

        private void GlControl_Load(object sender, EventArgs e)
        {
            Globals.OpenGLVersion = GL.GetString(StringName.Version);

            Utils.Defines_The_OpenGL_Used();

            GL.Viewport(0, 0, glControl.Width, glControl.Height);
            GL.ClearColor(Globals.SkyColor);

            GL.Enable(EnableCap.DepthTest);
            GL.Enable(EnableCap.Texture2D);
            GL.LineWidth(1.5f);

            DataBase.NoTextureIdGL = Texture.GetTextureIdGL(Properties.Resources.NoTexture);
            DataBase.TransparentTextureIdGL = Texture.GetTextureIdGL(Properties.Resources.Transparent);
            DataBase.SolidTextureIdGL = Texture.GetTextureIdGL(Properties.Resources.SolidTexture);

            using (var whiteBmp = new System.Drawing.Bitmap(1, 1))
            {
                whiteBmp.SetPixel(0, 0, System.Drawing.Color.White);
                DataBase.WhiteTextureIdGL = Texture.GetTextureIdGL(whiteBmp);
            }

            if (Globals.UseOldGL)
            {
                Utils.StartLoadNoShader_OldGL();
            }
            else 
            {
                Utils.StartLoadShader();
            }     

            Utils.StartLoadObjsModels();

            // ITM / ETM / Em models are read from the game files when they are on the screen for the first time
            System.Threading.Tasks.Task.Run(() => GameFile.DeleteOldCaches());

            glControl.SwapBuffers();

            // No-op now (RenderLoop_Idle reads Globals.TargetFPS live every iteration - see the
            // "Render loop" region); kept as a call for compatibility with BuildFpsLimitMenu's
            // original call site, which is unaffected by the render-loop change.
            ApplyRenderTimerInterval();

            glResourcesLoaded = true;
            CrashLog.Write("OpenGL " + GL.GetString(StringName.Version) + " | " + GL.GetString(StringName.Renderer));
            QueueSessionRestore();

            SetPerformanceMonitorVisible(Globals.PerformanceMonitorEnabled);

            if (!string.IsNullOrEmpty(pendingProjectPathToOpen))
            {
                string path = pendingProjectPathToOpen;
                pendingProjectPathToOpen = null;
                BeginInvoke((MethodInvoker)(() => OpenProjectFile(path)));
            }

            // MainForm was never hidden (unlike an earlier version of this that tried
            // SetVisibleCore to suppress it) - it's been visible under the splash screen the
            // whole time, same as Re4QuadNewAge's own MainForm. Closing the splash here just
            // uncovers it; the TopMost toggle (same trick the reference uses) makes sure it
            // actually comes to the front instead of staying behind whatever else is open.
            loadingScreen?.Close?.Invoke();
            TopMost = true;
            TopMost = false;
        }

        // If the gizmo ever throws (e.g. a GLSL feature the current GL driver/Wine-Winlator
        // translation doesn't support), stop trying to render it for the rest of the session
        // instead of risking another crash on every subsequent frame.
        private bool gizmoDisabledAfterError = false;

        [System.Runtime.ExceptionServices.HandleProcessCorruptedStateExceptions]
        [System.Security.SecurityCritical]
        private void GlControl_Paint(object sender, PaintEventArgs e)
        {
            if (!glResourcesLoaded || clearingScene) return;
            try { PaintScene(); }
            catch (AccessViolationException ex)
            {
                CrashLog.Write("Native OpenGL fault while drawing. Room=" + DataBase.SelectedRoom?.GetRoomInfo.RoomKey +
                    " EFF=" + Globals.FilePathEFFBLOB + " ETS=" + Globals.FilePathETS, ex);
                Environment.FailFast("Native OpenGL error. See the QuadRemake crash log.", ex);
            }
        }

        private void PaintScene()
        {
            // smooth FOV transition: exponential ease toward the target, frame-rate
            // independent, rebuilds the projection matrix while moving (Ctrl+Wheel)
            long nowMs = fovStopwatch.ElapsedMilliseconds;
            float fovDt = lastFovStopwatchMs < 0 ? 0.016f : (nowMs - lastFovStopwatchMs) / 1000f;
            lastFovStopwatchMs = nowMs;
            if (fovDt <= 0f) fovDt = 1e-4f;
            else if (fovDt > 0.25f) fovDt = 0.25f;

            if (Math.Abs(fovTarget - fovCurrent) > 0.02f)
            {
                float k = 1f - (float)Math.Exp(-16.0 * fovDt);
                fovCurrent += (fovTarget - fovCurrent) * k;
                Globals.FOV = fovCurrent;
                ProjMatrix = ReturnNewProjMatrix();
            }

            // "Move With the Camera": drag the attached objects along before drawing this frame
            if (MoveObj.MoveWithCameraActive)
            {
                MoveObj.UpdateMoveWithCamera(camera);
            }

            //TheRender.RenderToSelect(ref camMtx, ref ProjMatrix); // este é da seleção
            RefreshLinkedEntries();
            RefreshFileEditMarkers();
            UpdateCamButtons();
            TheRender.Render(ref camMtx, ref ProjMatrix, camera.SelectedObjPosY(), camera.Position); // rederiza todos os objetos do GL;

            if (!TheRender.CameraViewState.ActiveThisFrame)
            {
                try { if (PrepareGizmo()) gizmoTool.Gizmo.Render(hoveredGizmoAxis); }
                catch (Exception gizmoEx) { DisableGizmoAfterError(gizmoEx); }
                RenderPartBox();
            }
            RenderViewportBox();

            glControl.SwapBuffers();

            performanceTracker?.RegisterFrame();
        }

        #endregion


        #region botões do menu edit

        private void toolStripMenuItemAddNewObj_Click(object sender, EventArgs e)
        {
            ShowAddNewObject();
        }

        private void ShowAddNewObject(GroupType? initialType = null, Object3D preferredObject = null)
        {
            AddNewObjForm form = new AddNewObjForm(initialType, preferredObject);
            form.OnButtonOk_Click += () =>
            {
                if (form.AddedCameraEntries.Count != 0)
                {
                    var rows = new Dictionary<int, TreeNode>();
                    AddCamEntryRows(rows, form.AddedCameraEntries);
                    treeViewObjs.SelectedNodes = rows;
                    rows.Values.FirstOrDefault()?.EnsureVisible();
                }
                glControl.Invalidate();
            };
            using (form) // ShowDialog does not free the window
            using (UndoManager.TrackAll(Lang.T("Add entries")))
            {
                form.ShowDialog();
            }
        }

        private void toolStripMenuItemDeleteSelectedObj_Click(object sender, EventArgs e)
        {
            if (SmdParts.Active && SmdParts.Count > 0) { DeleteParts(); return; }
            string question = Lang.GetText(eLang.DeleteObjDialog);
            if (DataBase.FileSMD != null && SelectedMapObjects().Any(DataBase.FileSMD.IsScripted)) question += Environment.NewLine + Environment.NewLine + Lang.GetText(eLang.MapDeleteScripted);
            if (MessageBox.Show(question, Lang.GetText(eLang.DeleteObjWarning), MessageBoxButtons.OKCancel) == DialogResult.OK)
            {
                var selected = DataBase.SelectedNodes.Values.OfType<Object3D>().ToArray();
                int count = selected.Length;
                bool onlyRtp = count != 0 && selected.All(node => node.Group == GroupType.RTP);
                if (!AskDeleteMessages(selected)) return;
                string action = Lang.T(onlyRtp ? "Delete {0} RTP nodes" : "Delete {0} entries", count);
                treeViewObjs.BeginUpdate();
                try
                {
                    using (UndoManager.TrackSelected(action))
                    {
                        DeleteSelectedEntries();
                    }
                    treeViewObjs.SelectedNodes = null;
                    RefreshLinkedEntries();
                }
                finally { treeViewObjs.EndUpdate(); }
                ShowEditStatus(Lang.T(onlyRtp ? "Deleted {0} RTP nodes" : "Deleted {0} entries", count));
                glControl.Invalidate();
            }
        }

        private void DeleteSelectedEntries()
        {
            // Same reasoning applies to AVL locks: RemoveLockID does a List.RemoveAt,
            // which shifts every later index down by one - multi-delete must also
            // happen last, sorted highest-ID first.
            var rtpIds = new List<ushort>();
            var avlIds = new List<ushort>();
            var smxIds = new List<ushort>();
            var mdtIds = new List<ushort>();
            var changedGroups = new HashSet<IChangeAmountIndexFix>();

            foreach (Object3D item in DataBase.SelectedNodes.Values)
            {
                if (item.Group == GroupType.RTP)
                {
                    rtpIds.Add(item.ObjLineRef);
                    continue;
                }

                if (item.Group == GroupType.AVL)
                {
                    avlIds.Add(item.ObjLineRef);
                    continue;
                }

                if (item.Group == GroupType.MDT)
                {
                    mdtIds.Add(item.ObjLineRef);
                    continue;
                }

                if (item.Group == GroupType.SMX)
                {
                    smxIds.Add(item.ObjLineRef);
                    continue;
                }

                if (item.Group == GroupType.ESL)
                {
                    ClearEnemy(item);
                }
                else if (item.Group == GroupType.ETS)
                {                    
                    ((EtcModelNodeGroup)item.Parent).ChangeAmountMethods.RemoveLineID(item.ObjLineRef);
                    item.Remove();
                }
                else if (item.Group == GroupType.ITA || item.Group == GroupType.AEV)
                {
                    DataBase.Extras.RemoveObj(item.ObjLineRef, Utils.GroupTypeToSpecialFileFormat(item.Group));
                    ((SpecialNodeGroup)item.Parent).ChangeAmountMethods.RemoveLineID(item.ObjLineRef);
                    item.Remove();
                }
                else if (item.Parent is Re4QuadExtremeEditor.src.Class.Interfaces.INodeChangeAmount changeAmountParent)
                {
                    // not the EFF Effect Groups: their entries refer to them by number
                    if (item.Parent is IChangeAmountIndexFix indexed && !(item.Parent is NewAge_EFF_EffectGroup_NodeGroup)) changedGroups.Add(indexed);
                    changeAmountParent.ChangeAmountMethods.RemoveLineID(item.ObjLineRef);
                    item.Remove();
                }
            }

            if (mdtIds.Count > 0) DeleteMessages(mdtIds);

            if (rtpIds.Count > 0) DataBase.FileRTP?.RemoveNodes(rtpIds);

            if (avlIds.Count > 0)
            {
                avlIds.Sort((a, b) => b.CompareTo(a));
                foreach (ushort id in avlIds)
                {
                    try { DataBase.NodeAVL.ChangeAmountMethods.RemoveLineID(id); } catch { }
                }
                // RemoveLockID renumbers every lock after the removed one, so the
                // tree (which still shows the old IDs) must be rebuilt from scratch
                // rather than just removing the deleted TreeNode items.
                RebuildAvlTree();
            }

            if (smxIds.Count > 0)
            {
                // RemoveEntryID shifts every later record down by one (and fixes UseSMXID), so delete highest ID first
                // and rebuild the tree from the file afterwards.
                smxIds.Sort((a, b) => b.CompareTo(a));
                foreach (ushort id in smxIds)
                {
                    try { DataBase.NodeSMX.ChangeAmountMethods.RemoveLineID(id); } catch { }
                }
                RebuildSmxTree();
                FileManager.ApplySmxToRoom();
            }

            // Lights and EFF entries store their place in the list: without this a deleted one leaves a hole, and
            // the saved file loses the last entry or gets cut in the middle.
            foreach (IChangeAmountIndexFix group in changedGroups) group.OnDeleteNode();
        }

        /// <summary>Rebuilds the SMX TreeView nodes from DataBase.FileSMX.Entries after a delete renumbers the list.</summary>
        private void RebuildSmxTree()
        {
            if (DataBase.FileSMX == null) return;

            DataBase.NodeSMX.Nodes.Clear();
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < DataBase.FileSMX.Entries.Count; iN++)
            {
                nodes.Add(Object3D.CreateNewInstance(GroupType.SMX, iN));
            }
            DataBase.NodeSMX.Nodes.AddRange(nodes.ToArray());
        }

        /// <summary>
        /// Rebuilds the AVL TreeView nodes from DataBase.FileAVL.Locks after any
        /// operation that renumbers the list (delete). Same shape as the node-building
        /// loop in FileManager.LoadFileAVL.
        /// </summary>
        private void RebuildAvlTree()
        {
            if (DataBase.FileAVL == null) return;

            DataBase.NodeAVL.Nodes.Clear();
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < DataBase.FileAVL.Locks.Count; iN++)
            {
                nodes.Add(Object3D.CreateNewInstance(GroupType.AVL, iN));
            }
            DataBase.NodeAVL.Nodes.AddRange(nodes.ToArray());
        }

        /// <summary>
        /// Duplicate Object (Ctrl+D). Replaces the manual "copy Line array, Add Object,
        /// select it, paste Line array" workflow with a single action: adds a new object of
        /// the same type right next to each selected object and copies the source object's
        /// raw Line byte[] onto it directly via PropertyMethods.ReturnLine/SetLine, without
        /// going through the PropertyGrid at all.
        /// <para>ESL has a fixed number of enemies: the copy is written over the next one (DuplicateEnemies).</para>
        /// </summary>
        private void toolStripMenuItemDuplicateObj_Click(object sender, EventArgs e)
        {
            var selected = DataBase.SelectedNodes.Values.OfType<Object3D>().ToArray();
            string action = selected.Length == 1 && (selected[0].Group == GroupType.EFF_Table7_Effect_0 || selected[0].Group == GroupType.EFF_Table8_Effect_1)
                ? Lang.T("Duplicate EFF group") : Lang.T("Duplicate {0} entries", selected.Length);
            using (UndoManager.TrackSelected(action))
            {
                DuplicateObjSelected();
            }
        }

        private void DuplicateObjSelected()
        {
            if (treeViewObjs.SelectedNodes == null || treeViewObjs.SelectedNodes.Count == 0)
            {
                return;
            }

            List<Object3D> newNodes = DuplicateEnemies(DataBase.SelectedNodes.Values.OfType<Object3D>().Where(o => o.Group == GroupType.ESL).ToList());
            var camEntries = new SortedSet<ushort>(); // source CAM entries (trigger IDs), each copied once
            bool camNodeSelected = false;

            var selectedObjects = DataBase.SelectedNodes.Values.OfType<Object3D>().ToArray();
            var selectedEffGroups = new HashSet<(EffectEntryTableID Table, ushort Order)>();
            if (DataBase.FileEFF != null)
            {
                foreach (var group in selectedObjects.Where(node => node.Group == GroupType.EFF_Table7_Effect_0 || node.Group == GroupType.EFF_Table8_Effect_1))
                    if (DataBase.FileEFF.TryGetEffectGroup(group, out var table, out var order))
                        selectedEffGroups.Add((table, order));
            }

            foreach (Object3D item in selectedObjects)
            {
                Object3D newObj = null;

                switch (item.Group)
                {
                    case GroupType.ETS:
                        {
                            var parent = (EtcModelNodeGroup)item.Parent;
                            if (parent.PropertyMethods.ReturnLine != null && DataBase.FileETS.Lines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.ETS, newId);
                                parent.Nodes.Add(newObj);

                                // SetLine above copies the source's ETS_ID byte-for-byte (it's
                                // part of the raw Line it clones), so without this the duplicate
                                // ends up sharing the exact same ETS_ID as its source instead of
                                // getting its own. SetETS_ID keeps ETS_ID_List's own bookkeeping
                                // correct (same as SetLine already does for the value it copied
                                // in), so this is safe to call after the fact rather than trying
                                // to influence AddNewLineID's own unrelated auto-increment.
                                ushort sourceEtsId = parent.PropertyMethods.ReturnETS_ID(item.ObjLineRef);
                                ushort newEtsId = sourceEtsId == ushort.MaxValue ? sourceEtsId : (ushort)(sourceEtsId + 1);
                                parent.PropertyMethods.SetETS_ID(newId, newEtsId);
                            }
                        }
                        break;

                    case GroupType.ITA:
                    case GroupType.AEV:
                        {
                            var parent = (SpecialNodeGroup)item.Parent;
                            ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                            parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                            newObj = Object3D.CreateNewInstance(item.Group, newId);
                            parent.Nodes.Add(newObj);
                            DataBase.Extras.AddExtrasForObj(newObj, Utils.GroupTypeToSpecialFileFormat(item.Group));

                            // See the ETS case above for why this is needed: SetLine copies the
                            // source's Index byte (offset 0x36) as-is, so without this the
                            // duplicate shares the source's exact Index instead of getting its
                            // own. Index is a single byte, so the same byte.MaxValue overflow
                            // guard AddNewLineID itself uses applies here too.
                            byte sourceIndex = parent.PropertyMethods.ReturnSpecialIndex(item.ObjLineRef);
                            byte newIndex = sourceIndex == byte.MaxValue ? sourceIndex : (byte)(sourceIndex + 1);
                            parent.PropertyMethods.SetSpecialIndex(newId, newIndex);

                            // ITA items: SetLine also copied the source Second Index, which must be unique
                            // (it identifies the pickup), so give the copy the next free one.
                            if (item.Group == GroupType.ITA && parent.PropertyMethods.ReturnSpecialType(newId) == 0x03)
                            {
                                var used = DataBase.FileITA.SecundIndexList.Keys;
                                ushort max = used.Count > 0 ? used.Max() : (ushort)0;
                                parent.PropertyMethods.SetSecundIndex(newId, max == ushort.MaxValue ? max : (ushort)(max + 1));
                            }
                        }
                        break;

                    case GroupType.DSE:
                        {
                            var parent = (NewAge_DSE_NodeGroup)item.Parent;
                            if (DataBase.FileDSE.Lines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.DSE, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.FSE:
                        {
                            var parent = (NewAge_FSE_NodeGroup)item.Parent;
                            if (DataBase.FileFSE.Lines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.FSE, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.SAR:
                    case GroupType.EAR:
                        {
                            var parent = (NewAge_ESAR_NodeGroup)item.Parent;
                            ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                            parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                            newObj = Object3D.CreateNewInstance(item.Group, newId);
                            parent.Nodes.Add(newObj);
                        }
                        break;

                    case GroupType.OSD:
                        {
                            var parent = (NewAge_OSD_NodeGroup)item.Parent;
                            if (DataBase.FileOSD != null && DataBase.FileOSD.Lines.Count < 1000 && DataBase.FileOSD.Lines.ContainsKey(item.ObjLineRef))
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                DataBase.FileOSD.Lines[newId] = DataBase.FileOSD.Lines[item.ObjLineRef].Clone();
                                newObj = Object3D.CreateNewInstance(GroupType.OSD, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.ANM:
                        newObj = DuplicateAnmNode(item);
                        break;

                    case GroupType.MDT:
                        newObj = DuplicateMdtNode(item);
                        break;

                    case GroupType.SLD:
                        newObj = null; // a SLD file holds exactly one object
                        break;

                    case GroupType.SAT:
                    case GroupType.EAT:
                        newObj = DuplicateCollisionNode(item);
                        break;

                    case GroupType.SHD:
                    case GroupType.BLK_CONNECT:
                    case GroupType.BLK_AREA:
                    case GroupType.BLK_VOLUME:
                        newObj = DuplicateShdBlkNode(item);
                        break;

                    case GroupType.EMI:
                        {
                            var parent = (NewAge_EMI_NodeGroup)item.Parent;
                            if (DataBase.FileEMI.Lines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.EMI, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.AVL:
                        {
                            // AddNewLockID appends a blank template lock at the end of the
                            // list (no renumbering happens on add, only on remove), so this
                            // is safe to treat like EMI: add blank, then copy the source's
                            // raw 128 bytes over it and place the node right after the source.
                            var parent = (NewAge_AVL_NodeGroup)item.Parent;
                            if (DataBase.FileAVL != null)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.AVL, newId);
                                int at = parent.Nodes.IndexOf(item);
                                parent.Nodes.Insert(at + 1, newObj);
                            }
                        }
                        break;

                    case GroupType.SMX:
                        {
                            // AddNewEntryID appends a default record at the end; copy the source's 144 bytes over it
                            // and give it a free ModelNo (UseSMXID); the node is added at the end, like the record.
                            var parent = (NewAge_SMX_NodeGroup)item.Parent;
                            if (DataBase.FileSMX != null && DataBase.FileSMX.Entries.Count >= Consts.AmountLimitSMX)
                            {
                                MessageBox.Show(string.Format(Lang.GetText(eLang.SmxLimitReached), Consts.AmountLimitSMX), Lang.GetText(eLang.NodeSMX), MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                            else if (DataBase.FileSMX != null)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                if (newId != ushort.MaxValue)
                                {
                                    parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                    DataBase.FileSMX.Entries[newId].UseSMXID = DataBase.FileSMX.NextFreeModelNo(); // the copy needs its own ModelNo (the game takes the first record that matches)
                                    newObj = Object3D.CreateNewInstance(GroupType.SMX, newId);
                                    parent.Nodes.Add(newObj);
                                    FileManager.ApplySmxToRoom();
                                }
                            }
                        }
                        break;

                    case GroupType.RTP:
                        {
                            // RTP duplicates retain the source position and link back to it.
                            var parent = (NewAge_RTP_NodeGroup)item.Parent;
                            if (DataBase.FileRTP != null)
                            {
                                ushort newId = DataBase.FileRTP.DuplicateNode(item.ObjLineRef);
                                if (newId != ushort.MaxValue)
                                {
                                    newObj = Object3D.CreateNewInstance(GroupType.RTP, newId);
                                    int at = parent.Nodes.IndexOf(item);
                                    parent.Nodes.Insert(at + 1, newObj);
                                }
                            }
                        }
                        break;

                    case GroupType.ESE:
                        {
                            var parent = (NewAge_ESE_NodeGroup)item.Parent;
                            if (DataBase.FileESE.Lines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.ESE, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.LIT_GROUPS:
                        {
                            var parent = (NewAge_LIT_Groups_NodeGroup)item.Parent;
                            if (DataBase.FileLIT.LightGroups.Lines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.LIT_GROUPS, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.LIT_ENTRYS:
                        {
                            var parent = (NewAge_LIT_Entrys_NodeGroup)item.Parent;
                            if (DataBase.FileLIT.LightEntrys.Lines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                // the copy must stay in the Light Group of the source (AddNewLineID always uses Group 0)
                                parent.PropertyMethods.SetGroupOrderID(newId, parent.PropertyMethods.GetGroupOrderID(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.LIT_ENTRYS, newId);
                                parent.Nodes.Add(newObj);
                                parent.OnMoveNode(); // renumber EntryOrderID of every group by tree order, now that the copy is in the tree
                            }
                        }
                        break;

                    case GroupType.EFF_EffectEntry:
                        {
                            var entries = DataBase.FileEFF._TableEffectEntry;
                            if (entries.EffectEntry.Count < Consts.AmountLimitEFF_EffectEntry &&
                                entries.EffectEntry.TryGetValue(item.ObjLineRef, out var source) &&
                                !selectedEffGroups.Contains((source.TableID, source.GroupOrderID)))
                            {
                                ushort newId = entries.AddEffectEntry(source.TableID, source.GroupOrderID, source.Line);
                                newObj = Object3D.CreateNewInstance(GroupType.EFF_EffectEntry, newId);
                                DataBase.NodeEFF_EffectEntry.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.EFF_Table7_Effect_0:
                    case GroupType.EFF_Table8_Effect_1:
                        {
                            var table = item.Group == GroupType.EFF_Table7_Effect_0 ? EffectEntryTableID.Table7 : EffectEntryTableID.Table8;
                            var copy = DataBase.FileEFF.CreateEffectGroup(table, item.ObjLineRef);
                            if (copy.HasValue)
                            {
                                newObj = Object3D.CreateNewInstance(item.Group, copy.Value.GroupId);
                                item.Parent.Nodes.Add(newObj);
                                foreach (ushort id in copy.Value.EntryIds)
                                    DataBase.NodeEFF_EffectEntry.Nodes.Add(Object3D.CreateNewInstance(GroupType.EFF_EffectEntry, id));
                                if (copy.Value.EarId is ushort earId)
                                    DataBase.NodeEFF_Table2.Nodes.Add(Object3D.CreateNewInstance(GroupType.EFF_Table2, earId));
                            }
                        }
                        break;

                    case GroupType.EFF_Table9:
                        {
                            var parent = (NewAge_EFF_Table9Entry_NodeGroup)item.Parent;
                            if (DataBase.FileEFF._Table9.Table9Lines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.EFF_Table9, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.EFF_Table0:
                        {
                            var parent = (NewAge_EFF_Table0Entry_NodeGroup)item.Parent;
                            if (DataBase.FileEFF._Table0.TableLines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.EFF_Table0, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.EFF_Table1:
                        {
                            var parent = (NewAge_EFF_Table1Entry_NodeGroup)item.Parent;
                            if (DataBase.FileEFF._Table1.TableLines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.EFF_Table1, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.EFF_Table2:
                        {
                            var parent = (NewAge_EFF_Table2Entry_NodeGroup)item.Parent;
                            if (DataBase.FileEFF._Table2.TableLines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.EFF_Table2, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.EFF_Table3:
                        {
                            var parent = (NewAge_EFF_Table3Entry_NodeGroup)item.Parent;
                            if (DataBase.FileEFF._Table3.TableLines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.EFF_Table3, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.EFF_Table4:
                        {
                            var parent = (NewAge_EFF_Table4Entry_NodeGroup)item.Parent;
                            if (DataBase.FileEFF._Table4.TableLines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.EFF_Table4, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.EFF_Table6:
                        {
                            var parent = (NewAge_EFF_Table6Entry_NodeGroup)item.Parent;
                            if (DataBase.FileEFF._Table6.TableLines.Count < 10000)
                            {
                                ushort newId = parent.ChangeAmountMethods.AddNewLineID();
                                parent.PropertyMethods.SetLine(newId, parent.PropertyMethods.ReturnLine(item.ObjLineRef));
                                newObj = Object3D.CreateNewInstance(GroupType.EFF_Table6, newId);
                                parent.Nodes.Add(newObj);
                            }
                        }
                        break;

                    case GroupType.CAM:
                        if (DataBase.FileCAM != null)
                        {
                            int entry = DataBase.FileCAM.EntryOfCamNode(item.ObjLineRef);
                            if (entry >= 0) { camEntries.Add((ushort)entry); camNodeSelected = true; }
                        }
                        break;

                    case GroupType.CAM_ZONE:
                        if (DataBase.FileCAM != null) { camEntries.Add(item.ObjLineRef); }
                        break;

                    case GroupType.SMD:
                        if (DataBase.FileSMD != null && DataBase.FileSMD.Lines.ContainsKey(item.ObjLineRef) && DataBase.FileSMD.Lines.Count < ushort.MaxValue)
                        {
                            newObj = src.Class.Map.MapTools.Duplicate(DataBase.FileSMD, item.ObjLineRef);
                        }
                        break;

                    // GroupType.ESL is intentionally not handled: EnemyNodeGroup has no
                    // ChangeAmountMethods, matching the existing "Add New Object(s)" dialog
                    // which also doesn't offer ESL as an addable type.
                }

                if (newObj != null)
                {
                    newNodes.Add(newObj);
                }
            }

            var newZones = new List<int>();
            if (camEntries.Count > 0)
            {
                foreach (ushort entry in camEntries)
                {
                    int zoneId = DataBase.FileCAM.DuplicateEntry(entry);
                    if (zoneId >= 0) { newZones.Add(zoneId); }
                }
                // look the nodes up only now: every copy may rebuild both CAM trees
                foreach (Object3D node in (camNodeSelected ? DataBase.NodeCAM.Nodes : DataBase.NodeCAM_Zone.Nodes))
                {
                    int entry = camNodeSelected ? DataBase.FileCAM.EntryOfCamNode(node.ObjLineRef) : node.ObjLineRef;
                    if (newZones.Contains(entry)) { newNodes.Add(node); }
                }
                glControl.Invalidate();
            }

            if (newNodes.Count > 0 || newZones.Count > 0)
            {
                treeViewObjs.SelectedNodes = null;
                RefreshLinkedEntries();
                var newSelection = new Dictionary<int, TreeNode>();
                foreach (Object3D n in newNodes)
                {
                    TreeNode row = EffectEntryTreeRow(n);
                    newSelection[row.GetHashCode()] = row;
                }
                if (newZones.Count != 0) AddCamEntryRows(newSelection, newZones);
                treeViewObjs.SelectedNodes = newSelection;
                newSelection.Values.LastOrDefault()?.EnsureVisible();
                treeViewObjs.Refresh();
                glControl.Invalidate();
            }
        }

        private void toolStripMenuItemMoveUp_Click(object sender, EventArgs e)
        {
            using (UndoManager.TrackSelected())
            {
                MoveUpSelected();
            }
        }

        private void MoveUpSelected()
        {
            var ordernedSelectedNodes = DataBase.SelectedNodes.Values.OrderBy(n => n.Index);
            foreach (Object3D item in ordernedSelectedNodes)
            {
                if (item.Group == GroupType.ETS || item.Group == GroupType.ITA || item.Group == GroupType.AEV)
                {
                    int index = item.Index;     
                    if (index > 0)
                    {
                        var Parent = item.Parent;
                        item.Remove();
                        Parent.Nodes.Insert(index -1, item);
                    }
                }
            }
        }

        private void toolStripMenuItemMoveDown_Click(object sender, EventArgs e)
        {
            using (UndoManager.TrackSelected())
            {
                MoveDownSelected();
            }
        }

        private void MoveDownSelected()
        {
            var invSelectedNodes = DataBase.SelectedNodes.Values.OrderByDescending(n => n.Index);
            foreach (Object3D item in invSelectedNodes)
            {
                if (item.Group == GroupType.ETS || item.Group == GroupType.ITA || item.Group == GroupType.AEV)
                {
                    int index = item.Index;
                    var Parent = item.Parent;
                    if (index < Parent.GetNodeCount(false) -1)
                    {
                        item.Remove();
                        Parent.Nodes.Insert(index +1, item);
                    }                 
                }
            }
        }


        /// <summary>Edit > Search enemy of the ITA snake: the list of all enemies, the chosen one goes in every selected snake.</summary>
        private void InitSnakeEnemySearch()
        {
            var item = new ToolStripMenuItem(Lang.T("Search the enemy of an ITA snake")) { Name = "toolStripMenuItemSearchSnakeEnemy", ShortcutKeys = Keys.Control | Keys.F2 };
            item.Click += (s, e) => SearchSnakeEnemy();
            toolStripMenuItemEdit.DropDownItems.Insert(toolStripMenuItemEdit.DropDownItems.IndexOf(toolStripMenuItemSearch) + 1, item);
        }

        private void SearchSnakeEnemy()
        {
            var snakes = DataBase.SelectedNodes.Values.OfType<Object3D>().Where(node => node.Group == GroupType.ITA || node.Group == GroupType.AEV)
                .Select(node => PropertyFactory.Create(node, updateMethods)).OfType<SpecialProperty>().Where(p => p.HoldsEnemy).ToList();
            if (snakes.Count == 0)
            {
                MessageBox.Show(Lang.T("Select an ITA item with the number 1000 (snake) first."), Lang.T("Search the enemy of an ITA snake"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var search = new SearchForm(ListBoxProperty.EnemiesList.Values.ToArray(), new UshortObjForListBox(snakes[0].Snake_EnemyId_Hex, "")))
            using (UndoManager.TrackSelected())
            {
                search.Search += chosen =>
                {
                    var enemy = chosen as UshortObjForListBox;
                    if (enemy == null) return;
                    foreach (SpecialProperty snake in snakes) snake.Snake_EnemyId_Hex = enemy.ID;
                    updateMethods.UpdateTreeViewObjs();
                    updateMethods.UpdatePropertyGrid();
                    updateMethods.UpdateGL();
                };
                search.ShowDialog();
            }
        }

        private void toolStripMenuItemSearch_Click(object sender, EventArgs e)
        {
            var selectedObj = propertyGridObjs.SelectedObject;
            if (selectedObj is EnemyProperty enemy)
            {
                SearchForm search = new SearchForm(ListBoxProperty.EnemiesList.Values.ToArray(), new UshortObjForListBox(enemy.ReturnUshortFirstSearchSelect(), ""));
                search.Search += enemy.Searched;
                using (search) using (UndoManager.TrackSelected()) search.ShowDialog();
            }
            else if (selectedObj is EtcModelProperty etcModel)
            {
                SearchForm search = new SearchForm(ListBoxProperty.EtcmodelsList.Values.ToArray(), new UshortObjForListBox(etcModel.ReturnUshortFirstSearchSelect(), ""));
                search.Search += etcModel.Searched;
                using (search) using (UndoManager.TrackSelected()) search.ShowDialog();
            }
            else if (selectedObj is NewAge_AVL_Property avl)
            {
                SearchForm search = new SearchForm(ListBoxProperty.ItemsList.Values.ToArray(), new UshortObjForListBox(avl.ReturnUshortFirstSearchSelect(), ""));
                search.Search += avl.Searched;
                using (search) using (UndoManager.TrackSelected()) search.ShowDialog();
            }
            else if (selectedObj is SpecialProperty special)
            {
                var specialType = special.GetSpecialType();
                if (specialType == SpecialType.T03_Items || specialType == SpecialType.T11_ItemDependentEvents)
                {
                    SearchForm search = new SearchForm(ListBoxProperty.ItemsList.Values.ToArray(), new UshortObjForListBox(special.ReturnUshortFirstSearchSelect(), ""));
                    search.Search += special.Searched;
                    using (search) using (UndoManager.TrackSelected()) search.ShowDialog();
                }
                else
                {
                    RefInteractionType refType = (RefInteractionType)special.RefInteractionType;
                    TreeNodeGroup refGroup = null;
                    if (refType == RefInteractionType.Enemy || refType == RefInteractionType.TakeIdFromESL)
                    {
                        refGroup = DataBase.NodeESL;
                    }
                    else if (refType == RefInteractionType.EtcModel)
                    {
                        refGroup = DataBase.NodeETS;
                    }

                    if (refGroup != null && refGroup.Nodes.Count > 0)
                    {
                        byte currentIndex = special.RefInteractionIndex;
                        List<ByteObjForListBox> list = new List<ByteObjForListBox>();
                        ByteObjForListBox selectedEntry = null;
                        foreach (Object3D item in refGroup.Nodes)
                        {
                            byte lineId = (byte)item.ObjLineRef;
                            ByteObjForListBox entry = new ByteObjForListBox(lineId, lineId.ToString("D2") + ": " + item.AltText);
                            list.Add(entry);
                            if (lineId == currentIndex)
                            {
                                selectedEntry = entry;
                            }
                        }

                        SearchForm search = new SearchForm(list.Cast<object>().ToArray(), selectedEntry);
                        search.Search += obj =>
                        {
                            if (obj is ByteObjForListBox chosen)
                            {
                                special.RefInteractionIndex = chosen.ID;
                            }
                        };
                        using (search) search.ShowDialog();
                    }
                }
            }
        }


        #endregion


        #region Botoes do menu

        private void SelectRoom_onLoadButtonClick(object sender, EventArgs e)
        {
            if (sender is string == false)
            {
                string fullText = Lang.GetText(eLang.SelectedRoom) + ": " + sender.ToString();
                string text = fullText;
                // A 100 character item pushed the rest of the (Overflow=Never) menu bar out of view;
                // keep the bar item short and show the whole name as its tooltip.
                if (text.Length > 40)
                {
                    text = text.Substring(0, 40);
                    text += "...";
                }
                toolStripMenuItemSelectRoom.Text = text;
                toolStripMenuItemSelectRoom.ToolTipText = fullText;
            }
            else
            {
                toolStripMenuItemSelectRoom.Text = Lang.GetTextOr(eLang.SelectRoom, "Select Room");
            }

            if (Globals.AutoDefinedRoom)
            {
                if (DataBase.SelectedRoom != null)
                {
                    toolStripTextBoxDefinedRoom.Text = DataBase.SelectedRoom.GetRoomInfo.RoomId.ToString("X4");
                }
                else
                {
                    toolStripTextBoxDefinedRoom.Text = "0000";
                }
            }

            ShowMaps();

            // an SMX file open in the Tree overrides the .SMX the room was loaded with
            if (DataBase.FileSMX != null)
            {
                FileManager.ApplySmxToRoom();
                treeViewObjs.Refresh();
            }
        }

        private void toolStripMenuItemSelectRoom_Click(object sender, EventArgs e)
        {
            SelectRoomForm selectRoom = new SelectRoomForm();
            selectRoom.onLoadButtonClick += SelectRoom_onLoadButtonClick;
            selectRoom.AllowRoomLoad = () => ConfirmCloseRoomBanks();
            if (Globals.DarkMode)
                Re4QuadExtremeEditor.src.Forms.OptionsForm.ApplyDarkMode(new System.Collections.Generic.List<Form> { selectRoom });
            using (selectRoom)
            {
                if (glResourcesLoaded) glControl.MakeCurrent();
                selectRoom.ShowDialog();
                if (selectRoom.RoomLoaded && (DataBase.SelectedRoom == null || selectRoom.SelectedFileTypesToLoad.Count == 0))
                    ResetRoomBanks();
                if (DataBase.SelectedRoom != null && selectRoom.SelectedFileTypesToLoad.Count > 0)
                    LoadRoomFilesFromGameDirectory(DataBase.SelectedRoom.GetRoomInfo, selectRoom.SelectedDllVersion, selectRoom.SelectedFileTypesToLoad);
            }

            glControl.Invalidate();
        }

        /// <summary>
        /// VIEW/MOVE/Rotation/Scale dropdown next to Select Room (Blender Mode only). Only
        /// MOVE and Scale both do something now - Rotation is still a placeholder (gets its own
        /// gizmo later) and falls back to View/no-gizmo behavior for now. Switching away from
        /// MOVE or Scale mid-drag cleanly cancels the drag instead of leaving it dangling.
        ///
        /// This is the only UI for switching currentBlenderTool (the floating left-side button
        /// panel was removed per user request - it caused noticeable lag).
        /// </summary>
        private void GizmoModeComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            switch (orientationControl.GizmoModeComboBox.SelectedIndex)
            {
                case 1: SetBlenderTool(BlenderTool.Move); break;
                case 2: SetBlenderTool(BlenderTool.Rotation); break;
                case 3: SetBlenderTool(BlenderTool.Scale); break;
                default: SetBlenderTool(BlenderTool.View); break;
            }
        }

        /// <summary>
        /// Single place that actually switches currentBlenderTool - called by
        /// GizmoModeComboBox_SelectedIndexChanged. Cancels an in-progress gizmo drag
        /// when switching away from Move/Scale, keeps the combo box's own SelectedIndex in sync,
        /// and shows/hides the Transform Orientation combo box (only meaningful while Move or
        /// Scale is the active tool).
        /// </summary>
        /// <summary>
        /// Maps the active BlenderTool to which Gizmo.GizmoMode should be drawn/picked - shared by
        /// RenderGizmoToSelectBuffer and the main Render call so both stay in sync.
        /// </summary>
        private Gizmo.GizmoMode CurrentGizmoMode()
        {
            if (currentBlenderTool == BlenderTool.Scale) return Gizmo.GizmoMode.Scale;
            if (currentBlenderTool == BlenderTool.Rotation) return Gizmo.GizmoMode.Rotate;
            return Gizmo.GizmoMode.Move;
        }

        private void SetBlenderTool(BlenderTool tool)
        {
            currentBlenderTool = tool;

            EndGizmoDrag();
            hoveredGizmoAxis = Gizmo.GizmoAxis.None;

            int comboIndex = tool == BlenderTool.Move ? 1 : tool == BlenderTool.Rotation ? 2 : tool == BlenderTool.Scale ? 3 : 0;
            if (orientationControl != null && orientationControl.GizmoModeComboBox.SelectedIndex != comboIndex)
            {
                orientationControl.GizmoModeComboBox.SelectedIndex = comboIndex;
            }

            // Orientation (Local/Global) is meaningful for Rotation too - Global locks rotation
            // to world axes regardless of the object's current facing, Local rotates relative to
            // it - same distinction Move/Scale already use, so show the same panel here.
            bool showOrientationPanel = tool == BlenderTool.Move || tool == BlenderTool.Scale || tool == BlenderTool.Rotation;
            orientationControl?.SetOrientationVisible(showOrientationPanel);

            glControl?.Invalidate();
        }

        /// <summary>
        /// Applies the orientation combo box's selection to gizmo.OrientationMode - replaces the
        /// old radioOrientationGlobal/Local CheckedChanged handlers.
        /// </summary>
        private void OrientationComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox source = (ComboBox)sender;
            int index = source.SelectedIndex;

            gizmoTool.Gizmo.OrientationMode = index == 1 ? Gizmo.GizmoOrientationMode.Global : Gizmo.GizmoOrientationMode.Local;
            glControl?.Invalidate();
        }


        /// <summary>
        /// Resolves and opens the checked file types (AEV/ITA/ETS/DSE/FSE/SAR/EAR/EMI/ESE/LIT/EFFBLOB/ESL)
        /// for the given room, from the RE4 UHD game directory configured in Options, according to
        /// the selected DLL/patch layout (Qingsheng / Raz0r / Without Any DLL). ESL is special-cased:
        /// it's not per-room, it's one of two fixed village-wide files chosen by room number.
        /// </summary>
        private void LoadRoomFilesFromGameDirectory(RoomInfo room, LoadRoomDllVersion version, List<string> fileTypes)
        {
            if (string.IsNullOrEmpty(Globals.DirectoryUHDRE4) || !System.IO.Directory.Exists(Globals.DirectoryUHDRE4))
            {
                MessageBox.Show(Lang.T("RE4 UHD game directory is not set (or doesn't exist). Set it first in Options > Paths > RE4 UHD Game Path."),
                    Lang.T("Load Files"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> notFound = new List<string>();

            ResetRoomBanks();
            var bankTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (version == LoadRoomDllVersion.SideLoadPlayer7z)
            {
                bankTypes.UnionWith(fileTypes.Where(type => RoomBank.FileTypes.Contains(type, StringComparer.OrdinalIgnoreCase)));
                if (bankTypes.Count != 0)
                {
                    string native = ResolveVillageEslFileName(room.RoomKey);
                    string eslPath = native == null ? null : Re4LfsConverter.FindFileOrLfs(Path.Combine(Globals.DirectoryUHDRE4, "BIO4", "Etc", native));
                    var paths = RoomBank.Discover(Globals.DirectoryUHDRE4, room.RoomKey, eslPath).Where(member => bankTypes.Contains(member.Type)).ToArray();
                    LoadSideLoadingBanks(room.RoomKey, paths, notFound);
                    notFound.AddRange(bankTypes.Where(type => !paths.Any(member => member.Type == type)));
                }
            }

            foreach (string ext in fileTypes)
            {
                if (bankTypes.Contains(ext)) continue;
                if (ext.Equals("ESL", StringComparison.OrdinalIgnoreCase))
                {
                    // ESL is not per-room like the other file types: RE4 UHD ships 8
                    // Emleon ESL files, each covering a whole story chapter's worth of
                    // rooms - see ResolveVillageEslFileName for the full room-range table.
                    string eslFileName = ResolveVillageEslFileName(room.RoomKey);
                    if (eslFileName == null)
                    {
                        notFound.Add(ext);
                        continue;
                    }

                    string eslPath = System.IO.Path.Combine(Globals.DirectoryUHDRE4, "BIO4", "Etc", eslFileName);
                    eslPath = Re4LfsConverter.FindFileOrLfs(eslPath);
                    if (eslPath == null)
                    {
                        notFound.Add(ext);
                        continue;
                    }

                    try
                    {
                        FileInfo eslFileInfo = new FileInfo(eslPath);
                        if (eslFileInfo.Length == 0) { notFound.Add(ext); continue; }
                        if (!ShareEsl(eslPath)) Re4LfsConverter.Read(eslPath, FileManager.LoadFileESL);
                        Globals.FilePathESL = eslPath;
                    }
                    catch (Exception ex)
                    {
                        Program.LogError(ex, "Load room file " + eslPath);
                        notFound.Add(ext);
                    }
                    continue;
                }

                // SMX: the .SMX the room was opened with, else the file of the chosen DLL layout (same lookup as the other types)
                string path = ext.Equals("SMX", StringComparison.OrdinalIgnoreCase)
                    ? ResolveSmxForLoadFiles(room, version)
                    : ext.Equals("SLD", StringComparison.OrdinalIgnoreCase)
                    ? (SldPreview.Unlocked ? Utils.ResolveSldFilePath(Globals.DirectoryUHDRE4, room.RoomKey) : null)
                    : ext.Equals("ANM", StringComparison.OrdinalIgnoreCase)
                    // the patch reads it only from here, whatever layout the other files use
                    ? Utils.ResolveRoomFilePath(Globals.DirectoryUHDRE4, LoadRoomDllVersion.SideLoadPlayer7z, room.RoomKey, ext)
                    : Utils.ResolveRoomFilePath(Globals.DirectoryUHDRE4, version, room.RoomKey, ext);
                if (string.IsNullOrEmpty(path) && (ext.Equals("OSD", StringComparison.OrdinalIgnoreCase) || ext.Equals("SAT", StringComparison.OrdinalIgnoreCase) || ext.Equals("EAT", StringComparison.OrdinalIgnoreCase)))
                {
                    path = Utils.ResolveRoomFileByExtension(Globals.DirectoryUHDRE4, room.RoomKey, ext.ToUpperInvariant());
                }
                if (string.IsNullOrEmpty(path))
                {
                    notFound.Add(ext);
                    continue;
                }
                try
                {
                    CrashLog.Write("Load room file " + ext + " " + path);
                    FileInfo fileInfo = new FileInfo(path);
                    if (fileInfo.Length == 0) { notFound.Add(ext); continue; }
                    using (FileStream stream = fileInfo.OpenRead())
                    {
                        switch (ext.ToUpperInvariant())
                        {
                            case "AEV": FileManager.LoadFileAEV_UHD(stream, fileInfo); Globals.FilePathAEV = path; break;
                            case "ITA": FileManager.LoadFileITA_UHD(stream, fileInfo); Globals.FilePathITA = path; break;
                            case "ETS": FileManager.LoadFileETS_UHD(stream, fileInfo); Globals.FilePathETS = path; break;
                            case "DSE": FileManager.LoadFileDSE(stream, fileInfo); Globals.FilePathDSE = path; break;
                            case "FSE": FileManager.LoadFileFSE(stream, fileInfo); Globals.FilePathFSE = path; break;
                            case "SAR": FileManager.LoadFileSAR(stream, fileInfo); Globals.FilePathSAR = path; break;
                            case "EAR": FileManager.LoadFileEAR(stream, fileInfo); Globals.FilePathEAR = path; break;
                            case "EMI": FileManager.LoadFileEMI_UHD(stream, fileInfo); Globals.FilePathEMI = path; break;
                            case "RTP": FileManager.LoadFileRTP(stream, fileInfo); Globals.FilePathRTP = path; break;
                            case "ESE": FileManager.LoadFileESE_UHD(stream, fileInfo); Globals.FilePathESE = path; break;
                            case "LIT": FileManager.LoadFileLIT_UHD(stream, fileInfo); Globals.FilePathLIT = path; break;
                            case "EFF": FileManager.LoadFileEFFBLOB(stream, SimpleEndianBinaryIO.Endianness.LittleEndian); Globals.FilePathEFFBLOB = path; break;
                            case "AVL": FileManager.LoadFileAVL(stream, fileInfo); Globals.FilePathAVL = path; break;
                            case "SMX": FileManager.LoadFileSMX(stream, fileInfo); Globals.FilePathSMX = path; break;
                            case "CAM": FileManager.LoadFileCAM(stream, fileInfo); Globals.FilePathCAM = path; break;
                            case "SAT": FileManager.LoadFileSAT(stream, fileInfo); Globals.FilePathSAT = path; break;
                            case "EAT": FileManager.LoadFileEAT(stream, fileInfo); Globals.FilePathEAT = path; break;
                            case "SHD": FileManager.LoadFileSHD_UHD(stream, fileInfo); Globals.FilePathSHD = path; break;
                            case "OSD": FileManager.LoadFileOSD(stream, fileInfo); Globals.FilePathOSD = path; break;
                            case "SLD": if (SldPreview.Unlocked) { FileManager.LoadFileSLD(stream, fileInfo); Globals.FilePathSLD = path; } break;
                            case "ANM": FileManager.LoadFileANM(stream, fileInfo); Globals.FilePathANM = path; break;
                            case "MDT": FileManager.LoadFileMDT(stream, fileInfo); Globals.FilePathMDT = path; break;
                            case "BLK": FileManager.LoadFileBLK_UHD(stream, fileInfo); Globals.FilePathBLK = path; break;
                            default: notFound.Add(ext); break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Program.LogError(ex, "Load room file " + path);
                    notFound.Add(ext);
                }
            }
            OpenMdtOfRoom();

            TreeViewUpdateSelecteds();
            glControl.Invalidate();

            if (notFound.Count > 0)
            {
                MessageBox.Show(Lang.T("Could not find/load: {0} for room {1}.", string.Join(", ", notFound), room.RoomKey),
                    Lang.T("Load Files"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// Path of the .SMX for "Load Files" of Select Room. Order: the .SMX the loaded room already found (it depends on the
        /// room model source, so it is empty when the model source is None / Xcar or differs from the DLL layout chosen
        /// here), then the file of the chosen DLL layout (Qingsheng BIO4\Data\Rxxx\0000.SMX, Raz0r FILES\STAGE\Rxxx\0000.SMX,
        /// without DLL ST?\Rxxx\*.SMX), then every model-source naming (_005 / _05 / 0000).
        /// </summary>
        private static string ResolveSmxForLoadFiles(RoomInfo room, LoadRoomDllVersion version)
        {
            var selected = DataBase.SelectedRoom;
            if (selected != null && !string.IsNullOrEmpty(selected.LoadedSmxPath) && File.Exists(selected.LoadedSmxPath))
            {
                return selected.LoadedSmxPath;
            }

            string byLayout = Utils.ResolveRoomFilePath(Globals.DirectoryUHDRE4, version, room.RoomKey, "SMX");
            if (!string.IsNullOrEmpty(byLayout) && File.Exists(byLayout))
            {
                return byLayout;
            }

            Re4QuadExtremeEditor.src.Class.Enums.RoomModelLoadSource[] sources = new Re4QuadExtremeEditor.src.Class.Enums.RoomModelLoadSource[]
            {
                Re4QuadExtremeEditor.src.Class.Enums.RoomModelLoadSource.Smd,
                Re4QuadExtremeEditor.src.Class.Enums.RoomModelLoadSource.SmdData,
                Re4QuadExtremeEditor.src.Class.Enums.RoomModelLoadSource.Smd0000,
                Re4QuadExtremeEditor.src.Class.Enums.RoomModelLoadSource.SmdStageRaz0r,
                Re4QuadExtremeEditor.src.Class.Enums.RoomModelLoadSource.SmdSideLoadPlayer7z
            };
            foreach (var source in sources)
            {
                string p = Re4QuadExtremeEditor.src.Class.RoomModelPaths.ResolveSmxPath(Globals.DirectoryUHDRE4, room.RoomKey, source);
                if (!string.IsNullOrEmpty(p) && File.Exists(p))
                {
                    return p;
                }
            }
            return null;
        }

        /// <summary>EmLeon load order list: which of the 8 Emleon ESL files each room loads.</summary>
        private static readonly Dictionary<string, string> EmleonRoomTable = BuildEmleonRoomTable();

        private static Dictionary<string, string> BuildEmleonRoomTable()
        {
            string[] lists =
            {
                "r100 r101 r102 r103 r104 r105 r106 r107 r108 r109 r10a r10b",
                "r10c r10d r10e r10f r111 r112 r113 r117 r118 r119 r11a r11b r11c r120 r11d r11e r11f r200",
                "r201 r202 r203 r207 r208",
                "r204 r205 r206 r209 r20a r20b r20d r20c r20e r20f r210",
                "r211 r212 r213 r214 r215 r216 r217 r218 r219 r222",
                "r220 r221 r223 r224 r225 r226 r227 r228 r229 r21a r21b r21d r22a",
                "r300 r301 r303 r304 r305 r306 r307 r308 r30b r30c r30e r309 r30a r310 r311 r30d r30f",
                "r315 r316 r317 r318 r31a r31b r31d r31c r320 r321 r322 r323 r324 r325 r326 r327 r328 r329 r330 r331 r332 r333"
            };
            var table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < lists.Length; i++)
            {
                foreach (string room in lists[i].Split(' '))
                {
                    table[room] = "Emleon0" + i + ".esl";
                }
            }
            return table;
        }

        /// <summary>
        /// Resolves which Emleon ESL file applies to the room key (e.g. "R108") using the EmLeon load order list.
        /// Returns null if the room is not in the list.
        /// </summary>
        private static string ResolveVillageEslFileName(string roomKey)
        {
            if (string.IsNullOrEmpty(roomKey)) { return null; }
            string value;
            return EmleonRoomTable.TryGetValue(roomKey.Trim(), out value) ? value : null;
        }

        private void toolStripMenuItemClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        // --- Udas Extract/Repack menu ---
        // Auto (folder-scanning) variants read the game path from Globals.DirectoryUHDRE4,
        // the same setting used by "Load Files" (Options > Diretory > RE4 UHD Game Path).
        // They run in the background (no progress dialog), matching the described behavior
        // where the user keeps working while extraction/repack happens silently.

        private bool EnsureGamePathIsSet()
        {
            if (string.IsNullOrEmpty(Globals.DirectoryUHDRE4) || !System.IO.Directory.Exists(Globals.DirectoryUHDRE4))
            {
                MessageBox.Show(Lang.T("RE4 UHD game directory is not set (or doesn't exist). Set it first in Options > Paths > RE4 UHD Game Path."),
                    "Udas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private void RunUdasBatchAsync(Func<UdasBatchProcessor.BatchResult> work)
        {
            // Runs on a background thread so the UI is never blocked while many StX folders are
            // scanned/converted; when it ends, a message box (OK) is shown back on the UI thread.
            System.Threading.Tasks.Task.Run(() =>
            {
                UdasBatchProcessor.BatchResult result = null;
                string crash = null;
                try { result = work(); }
                catch (Exception ex) { crash = ex.Message; }

                try
                {
                    BeginInvoke(new Action(() => ShowUdasBatchFinished(result, crash)));
                }
                catch (InvalidOperationException)
                {
                    // form already closed - nobody left to tell
                }
            });
        }

        private void ShowUdasBatchFinished(UdasBatchProcessor.BatchResult result, string crash)
        {
            if (crash != null)
            {
                MessageBox.Show(Lang.T("Udas stopped with an error:\n{0}", crash), "Udas", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            int errors = result?.Errors?.Count ?? 0;
            string text = Lang.T("Udas operation finished.");
            if (errors > 0)
            {
                text += "\n\n" + Lang.T("{0} error(s):", errors) + "\n" + string.Join("\n", result.Errors.Take(10));
                if (errors > 10) { text += "\n..."; }
            }
            MessageBox.Show(text, "Udas", MessageBoxButtons.OK, errors > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        private void toolStripMenuItemUdasExtractAllMaps_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.ExtractAllMaps(gamePath));
        }

        private void toolStripMenuItemUdasExtractVillage_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.ExtractSingleMap(gamePath, 1));
        }

        private void toolStripMenuItemUdasExtractCastle_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.ExtractSingleMap(gamePath, 2));
        }

        private void toolStripMenuItemUdasExtractIsland_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.ExtractSingleMap(gamePath, 3));
        }

        private void toolStripMenuItemUdasExtractMercenaries_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.ExtractSingleMap(gamePath, 4));
        }

        private void toolStripMenuItemUdasExtractSeparateWays_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.ExtractSingleMap(gamePath, 5));
        }

        private void toolStripMenuItemUdasExtractMap_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "Udas / LFS files (*.Udas;*.lfs)|*.Udas;*.lfs|All files (*.*)|*.*";
                dialog.Title = Lang.T("Extract Map");
                dialog.Multiselect = true;
                if (dialog.ShowDialog() != DialogResult.OK) { return; }

                string[] files = dialog.FileNames;
                RunUdasBatchAsync(() => UdasBatchProcessor.ExtractFiles(files));
            }
        }

        private void toolStripMenuItemUdasExtractFolder_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = Lang.T("Select folder to extract");
                if (dialog.ShowDialog() != DialogResult.OK) { return; }

                string folder = dialog.SelectedPath;
                RunUdasBatchAsync(() => UdasBatchProcessor.ExtractFolder(folder));
            }
        }

        private void toolStripMenuItemUdasRepackAllMaps_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.RepackAllMaps(gamePath));
        }

        private void toolStripMenuItemUdasRepackVillage_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.RepackSingleMap(gamePath, 1));
        }

        private void toolStripMenuItemUdasRepackCastle_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.RepackSingleMap(gamePath, 2));
        }

        private void toolStripMenuItemUdasRepackIsland_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.RepackSingleMap(gamePath, 3));
        }

        private void toolStripMenuItemUdasRepackMercenaries_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.RepackSingleMap(gamePath, 4));
        }

        private void toolStripMenuItemUdasRepackSeparateWays_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string gamePath = Globals.DirectoryUHDRE4;
            RunUdasBatchAsync(() => UdasBatchProcessor.RepackSingleMap(gamePath, 5));
        }

        private void toolStripMenuItemUdasRepackMap_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "Idxj files (*.Idxj)|*.Idxj|All files (*.*)|*.*";
                dialog.Title = Lang.T("Repack Map");
                dialog.Multiselect = true;
                if (dialog.ShowDialog() != DialogResult.OK) { return; }

                string[] files = dialog.FileNames;
                RunUdasBatchAsync(() => UdasBatchProcessor.RepackFiles(files));
            }
        }

        private ToolStripMenuItem toolStripMenuItemUdasCompressLfs;

        /// <summary>Udas > Repack > Compress to LFS: "[file].lfs" next to each chosen file.</summary>
        private void InitCompressLfsMenu()
        {
            toolStripMenuItemUdasCompressLfs = InsertMenuItemAfterText(toolStripMenuItemUdasRepackFolder, "toolStripMenuItemUdasCompressLfs", Lang.GetText(eLang.toolStripMenuItemUdasCompressLfs), (s, e) =>
            {
                using (OpenFileDialog dialog = new OpenFileDialog { Filter = "All files (*.*)|*.*", Title = Lang.GetText(eLang.toolStripMenuItemUdasCompressLfs), Multiselect = true })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                    string[] files = dialog.FileNames;
                    RunUdasBatchAsync(() => UdasBatchProcessor.CompressFiles(files));
                }
            });
        }

        private void toolStripMenuItemUdasRepackFolder_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = Lang.T("Select folder to repack");
                if (dialog.ShowDialog() != DialogResult.OK) { return; }

                string folder = dialog.SelectedPath;
                RunUdasBatchAsync(() => UdasBatchProcessor.RepackFolder(folder));
            }
        }

        // --- CAM room-file test menu items removed: superseded by the full
        // CAM implementation ported into the normal Load Files flow ---

        private void toolStripMenuItemCredits_Click(object sender, EventArgs e)
        {
            using (CreditsForm form = new CreditsForm()) form.ShowDialog();
        }

        private void toolStripMenuItemWelcomePanel_Click(object sender, EventArgs e)
        {
            // Manual reopen: does not touch Globals.WelcomeShown, so it won't affect whether
            // the wizard auto-shows on next startup.
            using (Re4QuadExtremeEditor.src.Forms.WelcomeWizardForm wizard = new Re4QuadExtremeEditor.src.Forms.WelcomeWizardForm(IsViewOptionOn))
            {
                wizard.ShowDialog(this);

                ApplyWizard(wizard, true);
            }
        }

        /// <summary>Loads the models again when the wizard asked for it, or when it changed a folder they come from.</summary>
        /// <summary>The part of the wizard that needs this window; the settings themselves are saved already.</summary>
        private void ApplyWizard(Re4QuadExtremeEditor.src.Forms.WelcomeWizardForm wizard, bool modelsAlreadyLoaded)
        {
            if (wizard.DialogResult != DialogResult.OK) return;

            var forms = Application.OpenForms.Cast<Form>().ToList();
            if (Globals.DarkMode) Re4QuadExtremeEditor.src.Forms.OptionsForm.ApplyDarkMode(forms);
            else Re4QuadExtremeEditor.src.Forms.OptionsForm.ApplyLightMode(forms);
            SetPerformanceMonitorVisible(Globals.PerformanceMonitorEnabled);
            ApplyHideMoveCameraPage();
            ApplyPropertySearchBarTheme();
            if (wizard.PanelSideChanged) RebuildUIForMode();

            SetViewOptions(wizard.ViewOptions);
            CollectShowOptionsState(true);

            if (wizard.ModelSourcesChanged)
            {
                Re4QuadExtremeEditor.src.Class.EmModels.Clear();
                Re4QuadExtremeEditor.src.Class.ItmModels.Clear();
            }
            ReloadAfterWizard(wizard, modelsAlreadyLoaded);
            glControl.Invalidate();

            if (wizard.RestartNeeded && MessageBox.Show(Lang.GetText(eLang.WelcomeWizardRestart), Lang.GetText(eLang.WelcomeWizardFormTitle), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                BeginInvoke(new Action(RestartApplicationForLanguageChange));
            }
        }

        private void ReloadAfterWizard(Re4QuadExtremeEditor.src.Forms.WelcomeWizardForm wizard, bool modelsAlreadyLoaded)
        {
            // not loaded yet: GlControl_Load will load them with the new folders
            if (!modelsAlreadyLoaded || (!wizard.ForceReloadModelsRequested && !wizard.FoldersChanged && !wizard.ModelSourcesChanged)) return;

            if (wizard.ForceReloadModelsRequested || wizard.FoldersChanged) Re4QuadExtremeEditor.src.Class.ModelReloader.Run(wizard.ForceReloadModelsRequested);

            // the reload drops the selected room: refresh the views like OptionsForm does
            SelectRoom_onLoadButtonClick("", EventArgs.Empty);
            UpdateTreeViewObjs();
            UpdatePropertyGrid();
            glControl.Invalidate();
        }

        private void toolStripMenuItemShortcuts_Click(object sender, EventArgs e)
        {
            using (Re4QuadExtremeEditor.src.Forms.ShortcutsForm form = new Re4QuadExtremeEditor.src.Forms.ShortcutsForm())
            {
                form.ShowDialog(this);
            }
        }

        private void toolStripMenuItemProfileSubMenu_Click(object sender, EventArgs e)
        {
            using (var form = new Re4QuadExtremeEditor.src.Forms.PresetManagerForm(camera, DataBase.SelectedNodes?.Values))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;

                // select what was added / changed, so it can be moved right away
                var newSelection = new Dictionary<int, TreeNode>();
                foreach (Object3D obj in form.Result.Objects) newSelection[obj.HashCodeID] = obj;
                treeViewObjs.SelectedNodes = null;
                treeViewObjs.SelectedNodes = newSelection;
                form.Result.Objects[form.Result.Objects.Count - 1].EnsureVisible();
                treeViewObjs.Refresh();
                glControl.Invalidate();
            }
        }

        private void toolStripMenuItemSavePreset_Click(object sender, EventArgs e)
        {
            List<Object3D> objects = Re4QuadExtremeEditor.src.Class.Preset.PresetService.FilterSupported(DataBase.SelectedNodes?.Values);
            if (objects.Count == 0)
            {
                string types = string.Join(", ", Re4QuadExtremeEditor.src.Class.Preset.PresetService.FileTypes.Where(t => !SldPreview.IsHiddenType(t.ToString())).Select(Re4QuadExtremeEditor.src.Class.Preset.PresetService.ShortName));
                MessageBox.Show(string.Format(Lang.GetText(eLang.PresetNothingSelected), types), Lang.GetText(eLang.PresetWindowTitle), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Re4QuadExtremeEditor.src.Forms.PresetManagerForm.SaveAsPreset(this, objects);
        }

        private void toolStripMenuItemOptions_Click(object sender, EventArgs e)
        {
            try
            {
                OptionsForm form = new OptionsForm();
                form.onLoadButtonClick += SelectRoom_onLoadButtonClick;
                form.OnOKButtonClick += UpdateTreeViewObjs;
                form.OnOKButtonClick += UpdatePropertyGrid;
                if (Globals.DarkMode)
                    Re4QuadExtremeEditor.src.Forms.OptionsForm.ApplyDarkMode(new System.Collections.Generic.List<Form> { form });
                using (form) form.ShowDialog();
                glControl.Invalidate();
            }
            catch (Exception ex)
            {
                Utils.LogCrash("toolStripMenuItemOptions_Click (OptionsForm)", ex);
                throw;
            }
        }


        #endregion


        #region botoes do menu view

        private void toolStripMenuItemHideRoomModel_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideRoomModel.Checked = !toolStripMenuItemHideRoomModel.Checked;
            Globals.RenderRoom = !toolStripMenuItemHideRoomModel.Checked;
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideEnemyESL_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideEnemyESL.Checked = !toolStripMenuItemHideEnemyESL.Checked;
            Globals.RenderEnemyESL = !toolStripMenuItemHideEnemyESL.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideEtcmodelETS_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideEtcmodelETS.Checked = !toolStripMenuItemHideEtcmodelETS.Checked;
            Globals.RenderEtcmodelETS = !toolStripMenuItemHideEtcmodelETS.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideItemsITA_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideItemsITA.Checked = !toolStripMenuItemHideItemsITA.Checked;
            Globals.RenderItemsITA = !toolStripMenuItemHideItemsITA.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideEventsAEV_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideEventsAEV.Checked = !toolStripMenuItemHideEventsAEV.Checked;
            Globals.RenderEventsAEV = !toolStripMenuItemHideEventsAEV.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        // NOTE: These types (DSE/FSE/SAR/EAR/EMI/ESE/LIT) don't yet have their position/rotation
        // offsets wired into MethodsForGL, so toggling these currently has no visible effect in the
        // 3D scene. The toggles are wired and ready; once the offsets are supplied, the render calls
        // in TheRender.cs will start drawing these objects and these flags will take effect.
        private void toolStripMenuItemHideDSE_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideDSE.Checked = !toolStripMenuItemHideDSE.Checked;
            Globals.RenderFileDSE = !toolStripMenuItemHideDSE.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideFSE_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideFSE.Checked = !toolStripMenuItemHideFSE.Checked;
            Globals.RenderFileFSE = !toolStripMenuItemHideFSE.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideSAR_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideSAR.Checked = !toolStripMenuItemHideSAR.Checked;
            Globals.RenderFileSAR = !toolStripMenuItemHideSAR.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideEAR_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideEAR.Checked = !toolStripMenuItemHideEAR.Checked;
            Globals.RenderFileEAR = !toolStripMenuItemHideEAR.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideEMI_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideEMI.Checked = !toolStripMenuItemHideEMI.Checked;
            Globals.RenderFileEMI = !toolStripMenuItemHideEMI.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideSMX_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideSMX.Checked = !toolStripMenuItemHideSMX.Checked;
            Globals.HideSmx = toolStripMenuItemHideSMX.Checked;
            FileManager.ApplySmxToRoom();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideAVL_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideAVL.Checked = !toolStripMenuItemHideAVL.Checked;
            Globals.RenderFileAVL = !toolStripMenuItemHideAVL.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideCAM_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideCAM.Checked = !toolStripMenuItemHideCAM.Checked;
            Globals.RenderFileCAM = !toolStripMenuItemHideCAM.Checked;
            Globals.RenderFileCAM_Zone = !toolStripMenuItemHideCAM.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideRTP_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideRTP.Checked = !toolStripMenuItemHideRTP.Checked;
            Globals.RenderFileRTP = !toolStripMenuItemHideRTP.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideESE_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideESE.Checked = !toolStripMenuItemHideESE.Checked;
            Globals.RenderFileESE = !toolStripMenuItemHideESE.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideLITGroups_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideLITGroups.Checked = !toolStripMenuItemHideLITGroups.Checked;
            Globals.RenderFileLIT_Groups = !toolStripMenuItemHideLITGroups.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideLITEntrys_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideLITEntrys.Checked = !toolStripMenuItemHideLITEntrys.Checked;
            Globals.RenderFileLIT_Entrys = !toolStripMenuItemHideLITEntrys.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideEFFBLOB_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideEFFBLOB.Checked = !toolStripMenuItemHideEFFBLOB.Checked;
            Globals.RenderFileEFFBLOB = !toolStripMenuItemHideEFFBLOB.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }


        private ToolStripMenuItem toolStripMenuItemShowScaleEnemy;

        private void InitShowScaleEnemyMenu()
        {
            toolStripMenuItemShowScaleEnemy = new ToolStripMenuItem { Name = "toolStripMenuItemShowScaleEnemy", Text = Lang.GetText(eLang.toolStripMenuItemShowScaleEnemy), CheckOnClick = true };
            toolStripMenuItemShowScaleEnemy.Click += (s, e) =>
            {
                Globals.ShowScaleEnemy = toolStripMenuItemShowScaleEnemy.Checked;
                glControl.Invalidate();
            };
            toolStripMenuItemSubMenuEnemy.DropDownItems.Add(toolStripMenuItemShowScaleEnemy);
            Re4QuadExtremeEditor.src.Class.Files.FileEnemyEslGroup.ScaleShown = () => toolStripMenuItemShowScaleEnemy.Checked = Globals.ShowScaleEnemy = true;
        }

        private ToolStripMenuItem toolStripMenuItemPlayEnemyAnimation;
        private ToolStripMenuItem toolStripMenuItemNextEnemyAnimation;
        private ToolStripMenuItem toolStripMenuItemPreviousEnemyAnimation;

        private ToolStripMenuItem toolStripMenuItemShowEnemyWeapons;
        private ToolStripMenuItem toolStripMenuItemShowEnemyEffects;
        private ToolStripMenuItem toolStripMenuItemEnemyEffectStage; // its items are in the order of EnemyEffectStage

        /// <summary>Animations, weapons and effects need the models of the game (EmXX.udas): with Xfile it asks, and changes the option. False = still Xfile.</summary>
        private static bool UseGameEnemies(string question, string title)
        {
            if (Globals.LoadModelEnemyBin) return true;
            if (MessageBox.Show(question, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            Globals.LoadModelEnemyBin = Globals.BackupConfigs.LoadModelEnemyBin = true;
            try { src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs); } catch (Exception) { }
            src.Class.EmModels.Clear();
            return true;
        }

        /// <summary>For the animation and the weapons: the option goes off again when the answer is no, it would do nothing.</summary>
        private bool KeepEnemyOption(ToolStripMenuItem option)
        {
            if (!option.Checked || restoringShowOptions) return option.Checked; // no question while the program starts
            string title = option == toolStripMenuItemPlayEnemyAnimation ? Lang.GetText(eLang.toolStripMenuItemPlayEnemyAnimation) : option.Text;
            bool ready = UseGameEnemies(Lang.T("The enemies are loaded from Xfile, they have no animations and no weapons. Load them from the game files (EmXX.udas)?"), title);
            if (!ready) option.Checked = false;
            else if (string.IsNullOrEmpty(Globals.DirectoryUHDRE4) || !System.IO.Directory.Exists(System.IO.Path.Combine(Globals.DirectoryUHDRE4, "BIO4", "Em")))
                MessageBox.Show(Lang.T("The animations and weapons are in BIO4\\Em of the game. Set the RE4 UHD folder in Options first."), title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return ready;
        }

        /// <summary>Says what is missing, without it the option would do nothing.</summary>
        private void CheckEnemyEffects()
        {
            string title = Lang.GetText(eLang.toolStripMenuItemShowEnemyEffects);
            if (!UseGameEnemies(Lang.GetText(eLang.EnemyEffectsNeedModels), title)) return; // the place of an effect is a bone of the model of the game
            if (string.IsNullOrEmpty(Globals.DirectoryUHDRE4) || !System.IO.Directory.Exists(System.IO.Path.Combine(Globals.DirectoryUHDRE4, "BIO4", "Em")))
                MessageBox.Show(Lang.GetText(eLang.EnemyEffectsNeedFolder), title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else if (!src.Class.Re4Eff.EffTextureLibrary.HasCore())
                MessageBox.Show(Lang.GetText(eLang.EnemyEffectsNeedCore), title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void InitEnemyAnimationMenu()
        {
            toolStripMenuItemShowEnemyEffects = new ToolStripMenuItem { Name = "toolStripMenuItemShowEnemyEffects", CheckOnClick = true };
            toolStripMenuItemShowEnemyEffects.Click += (s, e) =>
            {
                Globals.ShowEnemyEffects = toolStripMenuItemShowEnemyEffects.Checked;
                if (Globals.ShowEnemyEffects) CheckEnemyEffects();
                glControl.Invalidate();
            };
            toolStripMenuItemSubMenuEnemy.DropDownItems.Add(toolStripMenuItemShowEnemyEffects);
            toolStripMenuItemEnemyEffectStage = new ToolStripMenuItem { Name = "toolStripMenuItemEnemyEffectStage" };
            foreach (src.Class.Re4Eff.EnemyEffectStage stage in Enum.GetValues(typeof(src.Class.Re4Eff.EnemyEffectStage)))
            {
                src.Class.Re4Eff.EnemyEffectStage chosen = stage;
                var item = new ToolStripMenuItem { Name = "toolStripMenuItemEnemyEffect" + stage, Checked = stage == Globals.EnemyEffectStage };
                item.Click += (s, e) =>
                {
                    Globals.EnemyEffectStage = chosen;
                    foreach (ToolStripMenuItem other in toolStripMenuItemEnemyEffectStage.DropDownItems) other.Checked = other == item;
                    if (chosen != src.Class.Re4Eff.EnemyEffectStage.Always && !Globals.ShowEnemyEffects && !restoringShowOptions) toolStripMenuItemShowEnemyEffects.PerformClick();
                    glControl.Invalidate();
                };
                toolStripMenuItemEnemyEffectStage.DropDownItems.Add(item);
            }
            toolStripMenuItemSubMenuEnemy.DropDownItems.Add(toolStripMenuItemEnemyEffectStage);
            toolStripMenuItemShowEnemyWeapons = new ToolStripMenuItem { Name = "toolStripMenuItemShowEnemyWeapons", CheckOnClick = true };
            toolStripMenuItemShowEnemyWeapons.Click += (s, e) =>
            {
                Globals.ShowEnemyWeapons = KeepEnemyOption(toolStripMenuItemShowEnemyWeapons);
                glControl.Invalidate();
            };
            toolStripMenuItemSubMenuEnemy.DropDownItems.Add(toolStripMenuItemShowEnemyWeapons);
            toolStripMenuItemPlayEnemyAnimation = new ToolStripMenuItem { Name = "toolStripMenuItemPlayEnemyAnimation", CheckOnClick = true };
            toolStripMenuItemPlayEnemyAnimation.Click += (s, e) =>
            {
                Globals.PlayEnemyAnimation = KeepEnemyOption(toolStripMenuItemPlayEnemyAnimation);
                glControl.Invalidate();
            };
            toolStripMenuItemNextEnemyAnimation = new ToolStripMenuItem { Name = "toolStripMenuItemNextEnemyAnimation" };
            toolStripMenuItemNextEnemyAnimation.Click += (s, e) => ChangeEnemyAnimation(1);
            toolStripMenuItemPreviousEnemyAnimation = new ToolStripMenuItem { Name = "toolStripMenuItemPreviousEnemyAnimation" };
            toolStripMenuItemPreviousEnemyAnimation.Click += (s, e) => ChangeEnemyAnimation(-1);
            toolStripMenuItemSubMenuEnemy.DropDownItems.AddRange(new ToolStripItem[] {
                toolStripMenuItemPlayEnemyAnimation, toolStripMenuItemNextEnemyAnimation, toolStripMenuItemPreviousEnemyAnimation });
            toolStripMenuItemFirstEnemyAnimation = new ToolStripMenuItem { Name = "toolStripMenuItemFirstEnemyAnimation" };
            toolStripMenuItemFirstEnemyAnimation.Click += (s, e) => ChangeEnemyAnimation(-Globals.EnemyAnimationNumber);
            toolStripMenuItemListEnemyAnimations = new ToolStripMenuItem { Name = "toolStripMenuItemListEnemyAnimations" };
            toolStripMenuItemListEnemyAnimations.Click += (s, e) => ShowEnemyAnimations();
            toolStripMenuItemSubMenuEnemy.DropDownItems.AddRange(new ToolStripItem[] { toolStripMenuItemFirstEnemyAnimation, toolStripMenuItemListEnemyAnimations });
            RefreshEnemyAnimationMenuText();
        }

        private ToolStripMenuItem toolStripMenuItemFirstEnemyAnimation, toolStripMenuItemListEnemyAnimations;
        private EnemyAnimationsForm enemyAnimations;

        /// <summary>The game model of the enemy that was selected last. Null when there is none, or it has no animations.</summary>
        private static EmModels.Enemy SelectedEnemyModel()
        {
            Object3D node = DataBase.LastSelectNode as Object3D;
            if (node == null || node.Group != GroupType.ESL || !Globals.LoadModelEnemyBin) return null;
            var methods = DataBase.NodeESL.MethodsForGL;
            ushort id = node.ObjLineRef;
            EmModels.Enemy enemy = EmModels.GetOrLoad(methods.GetEnemyModelID(id), methods.GetEnemyFlags(id), methods.GetEnemySet(id));
            return enemy == null || enemy.Animator.MotionCount == 0 ? null : enemy;
        }

        private void ShowEnemyAnimations()
        {
            if (!UseGameEnemies(Lang.T("The enemies are loaded from Xfile, they have no animations and no weapons. Load them from the game files (EmXX.udas)?"), Lang.GetText(eLang.EnemyAnimationsTitle))) return;
            if (enemyAnimations != null && !enemyAnimations.IsDisposed) { enemyAnimations.Activate(); return; }
            enemyAnimations = new EnemyAnimationsForm(SelectedEnemyModel, number =>
            {
                if (!toolStripMenuItemPlayEnemyAnimation.Checked) toolStripMenuItemPlayEnemyAnimation.PerformClick();
                ChangeEnemyAnimation(number - Globals.EnemyAnimationNumber);
            });
            enemyAnimations.Show(this);
        }

        private void ChangeEnemyAnimation(int step)
        {
            Globals.EnemyAnimationNumber += step; // 0 = standing
            RefreshEnemyAnimationMenuText();
            glControl.Invalidate();
        }

        private void RefreshEnemyAnimationMenuText()
        {
            if (toolStripMenuItemPlayEnemyAnimation == null) return;
            toolStripMenuItemShowEnemyEffects.Text = Lang.GetText(eLang.toolStripMenuItemShowEnemyEffects);
            toolStripMenuItemEnemyEffectStage.Text = Lang.GetText(eLang.toolStripMenuItemEnemyEffectStage);
            var stages = new[] { eLang.EnemyEffectAlive, eLang.EnemyEffectAttack, eLang.EnemyEffectDamage, eLang.EnemyEffectDeath };
            for (int i = 0; i < stages.Length; i++) toolStripMenuItemEnemyEffectStage.DropDownItems[i].Text = Lang.GetText(stages[i]);
            toolStripMenuItemShowEnemyWeapons.Text = Lang.GetText(eLang.toolStripMenuItemShowEnemyWeapons);
            toolStripMenuItemPlayEnemyAnimation.Text = Lang.GetText(eLang.toolStripMenuItemPlayEnemyAnimation) + " (#" + Globals.EnemyAnimationNumber + ")";
            toolStripMenuItemNextEnemyAnimation.Text = Lang.GetText(eLang.toolStripMenuItemNextEnemyAnimation);
            toolStripMenuItemPreviousEnemyAnimation.Text = Lang.GetText(eLang.toolStripMenuItemPreviousEnemyAnimation);
            toolStripMenuItemFirstEnemyAnimation.Text = Lang.GetText(eLang.toolStripMenuItemFirstEnemyAnimation);
            toolStripMenuItemRunGame.Text = Lang.GetText(eLang.toolStripMenuItemRunGame);
            toolStripMenuItemListEnemyAnimations.Text = Lang.GetText(eLang.toolStripMenuItemListEnemyAnimations);
        }

        private void toolStripMenuItemHideDesabledEnemy_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideDesabledEnemy.Checked = !toolStripMenuItemHideDesabledEnemy.Checked;
            Globals.RenderDisabledEnemy = !toolStripMenuItemHideDesabledEnemy.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripTextBoxDefinedRoom_TextChanged(object sender, EventArgs e)
        {
            Globals.RenderEnemyFromDefinedRoom = ushort.Parse(toolStripTextBoxDefinedRoom.Text, System.Globalization.NumberStyles.HexNumber);
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripTextBoxDefinedRoom_KeyPress(object sender, System.Windows.Forms.KeyPressEventArgs e)
        {
            if (char.IsDigit(e.KeyChar) 
                || e.KeyChar == 'A'
                || e.KeyChar == 'B'
                || e.KeyChar == 'C'
                || e.KeyChar == 'D'
                || e.KeyChar == 'E'
                || e.KeyChar == 'F'
                || e.KeyChar == 'a'
                || e.KeyChar == 'b'
                || e.KeyChar == 'c'
                || e.KeyChar == 'd'
                || e.KeyChar == 'e'
                || e.KeyChar == 'f'
                )
            {
                if (toolStripTextBoxDefinedRoom.SelectionStart < toolStripTextBoxDefinedRoom.TextLength)
                {
                    int CacheSelectionStart = toolStripTextBoxDefinedRoom.SelectionStart;
                    StringBuilder sb = new StringBuilder(toolStripTextBoxDefinedRoom.Text);
                    sb[toolStripTextBoxDefinedRoom.SelectionStart] = e.KeyChar;
                    toolStripTextBoxDefinedRoom.Text = sb.ToString();
                    toolStripTextBoxDefinedRoom.SelectionStart = CacheSelectionStart + 1;
                }
            }
            e.Handled = true;
        }


        private void toolStripMenuItemShowOnlyDefinedRoom_Click(object sender, EventArgs e)
        {
            toolStripMenuItemShowOnlyDefinedRoom.Checked = !toolStripMenuItemShowOnlyDefinedRoom.Checked;
            Globals.RenderDontShowOnlyDefinedRoom = !toolStripMenuItemShowOnlyDefinedRoom.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemAutoDefineRoom_Click(object sender, EventArgs e)
        {
            toolStripMenuItemAutoDefineRoom.Checked = !toolStripMenuItemAutoDefineRoom.Checked;
            Globals.AutoDefinedRoom = toolStripMenuItemAutoDefineRoom.Checked;
        }

        private void toolStripMenuItemHideItemTriggerZone_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideItemTriggerZone.Checked = !toolStripMenuItemHideItemTriggerZone.Checked;
            Globals.RenderItemTriggerZone = !toolStripMenuItemHideItemTriggerZone.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        /// <summary>View > Item Options > Show Aura Type How in Game: draws the ITA "Item Aura Type" the way the game does (core EFF effects).</summary>
        private void toolStripMenuItemShowAuraTypeInGame_Click(object sender, EventArgs e)
        {
            toolStripMenuItemShowAuraTypeInGame.Checked = !toolStripMenuItemShowAuraTypeInGame.Checked;
            Globals.ItemAuraShowInGame = toolStripMenuItemShowAuraTypeInGame.Checked;
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideItemTriggerRadius_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideItemTriggerRadius.Checked = !toolStripMenuItemHideItemTriggerRadius.Checked;
            Globals.RenderItemTriggerRadius = !toolStripMenuItemHideItemTriggerRadius.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        /// <summary>
        /// Toggles rendering the snake item (Item id 1000) using the enemy model set in its
        /// Snake_EnemyId property (PropertyGrid, Snake Option category) instead of the snake's
        /// own item model. Global toggle, same pattern as the other Item Options checkboxes -
        /// it does not require a selection to be active, it only affects how snake items are
        /// drawn in the 3D view from now on.
        /// </summary>
        private void toolStripMenuItemChangeSnakeModel_Click(object sender, EventArgs e)
        {
            toolStripMenuItemChangeSnakeModel.Checked = !toolStripMenuItemChangeSnakeModel.Checked;
            Globals.RenderSnakeAsEnemyModel = toolStripMenuItemChangeSnakeModel.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        /// <summary>
        /// Toggles showing the snake item's tree label as the current Snake_EnemyId enemy's
        /// name instead of the snake's own "Snake in the box" name. Display-only - doesn't
        /// touch saved data, and is independent from Change Snake Model's render toggle.
        /// </summary>
        private void toolStripMenuItemChangeNameInTree_Click(object sender, EventArgs e)
        {
            toolStripMenuItemChangeNameInTree.Checked = !toolStripMenuItemChangeNameInTree.Checked;
            Globals.RenderSnakeNameInTree = toolStripMenuItemChangeNameInTree.Checked;
            treeViewObjs.Refresh();
        }


        /// <summary>
        /// AVL Option > Place at AEV Location: each AVL lock is drawn at the position of the AEV
        /// event it is linked to (AevNumber) instead of the world origin. Display-only global toggle.
        /// </summary>
        private void toolStripMenuItemAvlPlaceAtAevLocation_Click(object sender, EventArgs e)
        {
            toolStripMenuItemAvlPlaceAtAevLocation.Checked = !toolStripMenuItemAvlPlaceAtAevLocation.Checked;
            Globals.RenderAvlAtAevLocation = toolStripMenuItemAvlPlaceAtAevLocation.Checked;
            if (camera.isOrbitCamera())
            {
                // orbit target follows the AVL's (now different) camera position
                camera.UpdateCameraOrbitOnChangeValue();
                camMtx = camera.GetViewMatrix();
            }
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        /// <summary>
        /// AVL Option > Replace AVL Model with Item Model: each AVL lock is drawn with the model of
        /// the item selected in its Key ID instead of the default AVL model. Display-only global toggle.
        /// </summary>
        private void toolStripMenuItemAvlReplaceWithItemModel_Click(object sender, EventArgs e)
        {
            toolStripMenuItemAvlReplaceWithItemModel.Checked = !toolStripMenuItemAvlReplaceWithItemModel.Checked;
            Globals.RenderAvlWithItemModel = toolStripMenuItemAvlReplaceWithItemModel.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemItemPositionAtAssociatedObjectLocation_Click(object sender, EventArgs e)
        {
            toolStripMenuItemItemPositionAtAssociatedObjectLocation.Checked = !toolStripMenuItemItemPositionAtAssociatedObjectLocation.Checked;
            Globals.RenderItemPositionAtAssociatedObjectLocation = toolStripMenuItemItemPositionAtAssociatedObjectLocation.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideExtraObjs_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideExtraObjs.Checked = !toolStripMenuItemHideExtraObjs.Checked;
            Globals.RenderExtraObjs = !toolStripMenuItemHideExtraObjs.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideSpecialTriggerZone_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideSpecialTriggerZone.Checked = !toolStripMenuItemHideSpecialTriggerZone.Checked;
            Globals.RenderSpecialTriggerZone = !toolStripMenuItemHideSpecialTriggerZone.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemBadLocks_Click(object sender, EventArgs e)
        {
            toolStripMenuItemBadLocks.Checked = !toolStripMenuItemBadLocks.Checked;
            Globals.RenderBadLocks = toolStripMenuItemBadLocks.Checked;
            glControl.Invalidate();
        }

        private void toolStripMenuItemTriggerZoneCorners_Click(object sender, EventArgs e)
        {
            toolStripMenuItemTriggerZoneCorners.Checked = !toolStripMenuItemTriggerZoneCorners.Checked;
            Globals.RenderTriggerZonePoints = toolStripMenuItemTriggerZoneCorners.Checked;
            glControl.Invalidate();
        }

        private void toolStripMenuItemUseMoreSpecialColors_Click(object sender, EventArgs e)
        {
            toolStripMenuItemUseMoreSpecialColors.Checked = !toolStripMenuItemUseMoreSpecialColors.Checked;
            Globals.UseMoreSpecialColors = toolStripMenuItemUseMoreSpecialColors.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemEtcModelUseScale_Click(object sender, EventArgs e)
        {
            // Turning it ON requires "Enable Ets Model Scale" first: without the game-side
            // ForceETSApplyScale setting the game ignores ETS scale, so scaling in the editor
            // would show something the game never applies. Turning it OFF is always allowed.
            if (!toolStripMenuItemEtcModelUseScale.Checked && !IsEtsScaleEnabledInIni())
            {
                if (restoringShowOptions) return; // nobody clicked it: the setting of the game was turned off since the last time
                MessageBox.Show(Lang.T("Enable \"Enable Ets Model Scale\" first (View > Etcmodel Options), then you can use EtcModel Use Scale."),
                    ModOptionsTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            toolStripMenuItemEtcModelUseScale.Checked = !toolStripMenuItemEtcModelUseScale.Checked;
            Globals.RenderEtcmodelUsingScale = toolStripMenuItemEtcModelUseScale.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        /// <summary>
        /// Keeps the "EtcModel Use Scale" menu checkbox in sync with Globals.RenderEtcmodelUsingScale
        /// when the flag is changed from outside its own click handler - used by OptionsForm when
        /// switching into Blender Mode auto-enables it.
        /// </summary>
        public void SyncEtcModelUseScaleMenuChecked()
        {
            toolStripMenuItemEtcModelUseScale.Checked = Globals.RenderEtcmodelUsingScale;
            treeViewObjs.Refresh();
            glControl?.Invalidate();
        }

        // --- Mod loader options stored in [GAME PATH]\\Bin32\\*.ini (see ModExpansionIni) ---

        private static string ModOptionsTitle { get { return Lang.T("Mod Options"); } }

        private bool IsEtsScaleEnabledInIni()
        {
            string gamePath = Globals.DirectoryUHDRE4;
            return ModExpansionIni.TryGet(gamePath, ModExpansionIni.KeyEnableModExpansion, out bool expansion, out _)
                && ModExpansionIni.TryGet(gamePath, ModExpansionIni.KeyForceEtsApplyScale, out bool force, out _)
                && expansion && force;
        }

        private void ShowModIniKeyNotFound(string key)
        {
            MessageBox.Show(Lang.T("\"{0}\" was not found in any of these files inside Bin32:", key) + "\n"
                + "dinput8.ini, Winmm.ini, X3DAudio1_7.ini, D3d9.ini, Xinput1_3.ini",
                ModOptionsTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>Writes one key; shows the error and returns false if it failed.</summary>
        private bool SetModIniKey(string key, bool value)
        {
            if (ModExpansionIni.TrySet(Globals.DirectoryUHDRE4, key, value, out string file, out string error))
            {
                return true;
            }
            if (error != null)
            {
                MessageBox.Show(Lang.T("Could not write {0}", file) + "\n" + error, ModOptionsTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                ShowModIniKeyNotFound(key);
            }
            return false;
        }

        /// <summary>Re-reads the ini files and updates both menu check marks.</summary>
        private void RefreshModOptionMenus()
        {
            bool hasExpansion = ModExpansionIni.TryGet(Globals.DirectoryUHDRE4, ModExpansionIni.KeyEnableModExpansion, out bool expansion, out _);
            toolStripMenuItemEnableEnemySpeedScale.Checked = hasExpansion && expansion;
            toolStripMenuItemEnableEtsModelScale.Checked = IsEtsScaleEnabledInIni();
        }

        private void toolStripMenuItemEnableEnemySpeedScale_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string key = ModExpansionIni.KeyEnableModExpansion;

            if (!ModExpansionIni.TryGet(Globals.DirectoryUHDRE4, key, out bool current, out string file))
            {
                ShowModIniKeyNotFound(key);
                return;
            }

            if (current)
            {
                if (MessageBox.Show(Lang.T("Enemy Speed/Scale is currently enabled ({0} = true in {1}).\n\nDisable it?", key, System.IO.Path.GetFileName(file)),
                    ModOptionsTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
                if (SetModIniKey(key, false))
                {
                    MessageBox.Show(Lang.T("Enemy Speed/Scale disabled ({0} = false in {1}).", key, System.IO.Path.GetFileName(file)),
                        ModOptionsTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else if (SetModIniKey(key, true))
            {
                MessageBox.Show(Lang.T("Enemy Speed/Scale enabled ({0} = true in {1}).", key, System.IO.Path.GetFileName(file)),
                    ModOptionsTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            RefreshModOptionMenus();
        }

        private void toolStripMenuItemEnableEtsModelScale_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }
            string expansionKey = ModExpansionIni.KeyEnableModExpansion;
            string forceKey = ModExpansionIni.KeyForceEtsApplyScale;

            // 1) EnableModExpansion first: turned on if it is off, left alone if it is already on.
            if (!ModExpansionIni.TryGet(Globals.DirectoryUHDRE4, expansionKey, out bool expansion, out string expansionFile))
            {
                ShowModIniKeyNotFound(expansionKey);
                return;
            }

            // 2) ForceETSApplyScale is what actually makes the game apply the ETS scale.
            if (!ModExpansionIni.TryGet(Globals.DirectoryUHDRE4, forceKey, out bool force, out string forceFile))
            {
                ShowModIniKeyNotFound(forceKey);
                return;
            }

            if (expansion && force)
            {
                if (MessageBox.Show(Lang.T("Ets Model Scale is currently enabled ({0} = true in {1}).\n\nDisable it?", forceKey, System.IO.Path.GetFileName(forceFile)),
                    ModOptionsTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
                if (SetModIniKey(forceKey, false))
                {
                    MessageBox.Show(Lang.T("Ets Model Scale disabled ({0} = false in {1}).", forceKey, System.IO.Path.GetFileName(forceFile)),
                        ModOptionsTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                RefreshModOptionMenus();
                return;
            }

            if (!expansion && !SetModIniKey(expansionKey, true)) { return; }
            if (!force && !SetModIniKey(forceKey, true)) { RefreshModOptionMenus(); return; }

            // Linked option: Ets Model Scale on => EtcModel Use Scale on.
            Globals.RenderEtcmodelUsingScale = true;
            SyncEtcModelUseScaleMenuChecked();
            RefreshModOptionMenus();

            MessageBox.Show(Lang.T("Ets Model Scale enabled ({0} and {1} = true).\nEtcModel Use Scale was turned on too.", expansionKey, forceKey),
                ModOptionsTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Startup check: reads the Bin32 ini files, syncs the two menu check marks and tells
        /// the user whether Enemy Speed/Scale and Ets Model Scale are on. Nothing is changed
        /// automatically - if one is off the user enables it from the menu. Silent when the game
        /// path isn't set or the keys don't exist (nothing meaningful to report).
        /// </summary>
        private void CheckModOptionsAtStartup()
        {
            if (string.IsNullOrEmpty(Globals.DirectoryUHDRE4) || !System.IO.Directory.Exists(Globals.DirectoryUHDRE4)) { return; }

            if (!ModExpansionIni.TryGet(Globals.DirectoryUHDRE4, ModExpansionIni.KeyEnableModExpansion, out bool expansion, out _))
            {
                return;
            }
            bool hasForce = ModExpansionIni.TryGet(Globals.DirectoryUHDRE4, ModExpansionIni.KeyForceEtsApplyScale, out bool force, out _);
            bool etsOn = expansion && hasForce && force;

            RefreshModOptionMenus();

            // Game applies the ETS scale, so render it in the editor too.
            if (etsOn && !Globals.RenderEtcmodelUsingScale)
            {
                Globals.RenderEtcmodelUsingScale = true;
                SyncEtcModelUseScaleMenuChecked();
            }

            // No message box on startup anymore (it only synced the menu check marks above);
            // the state is still visible in the View menu.
        }

        // --- Player Options: Leon's spawn in the first map (bio4.exe, see LeonSpawnGroup) ---

        private void toolStripMenuItemChangeLeonSpawn_Click(object sender, EventArgs e)
        {
            if (!EnsureGamePathIsSet()) { return; }

            LeonSpawnGroup data = new LeonSpawnGroup();
            if (!data.TryLoad(Globals.DirectoryUHDRE4, out string error))
            {
                MessageBox.Show(error, Lang.T("Player Options"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LeonSpawnNodeGroup group = DataBase.NodeLeonSpawn;
            group.Nodes.Clear();
            group.Data = data;
            group.DisplayMethods = data.DisplayMethods;
            group.MoveMethods = data.MoveMethods;
            group.Nodes.Add(Object3D.CreateNewInstance(GroupType.LEON_SPAWN, LeonSpawnGroup.NodeId));

            if (!treeViewObjs.Nodes.Contains(group))
            {
                treeViewObjs.Nodes.Add(group);
            }
            group.Expand();

            toolStripMenuItemSaveLeonSpawn.Enabled = true;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemSaveLeonSpawn_Click(object sender, EventArgs e)
        {
            LeonSpawnGroup data = DataBase.NodeLeonSpawn.Data;
            if (data == null)
            {
                MessageBox.Show(Lang.T("Use \"Change Spawn Leon in first map\" first."), Lang.T("Player Options"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (data.TrySave(out string error))
            {
                MessageBox.Show(Lang.T("Leon spawn saved to:\n{0}\n\n(The original was kept once as bio4.exe.bak.)", data.ExePath),
                    Lang.T("Player Options"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(Lang.T("Could not save the Leon spawn:\n{0}", error), Lang.T("Player Options"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearLeonSpawn()
        {
            LeonSpawnNodeGroup group = DataBase.NodeLeonSpawn;
            if (group == null || group.Data == null) { return; }

            group.Nodes.Clear();
            group.Data = null;
            group.Remove();
            toolStripMenuItemSaveLeonSpawn.Enabled = false;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemShowInGameEff_Click(object sender, EventArgs e)
        {
            toolStripMenuItemShowInGameEff.Checked = !toolStripMenuItemShowInGameEff.Checked;
            Globals.EffShowInGame = toolStripMenuItemShowInGameEff.Checked;
            if (Globals.EffShowInGame && !toolStripMenuItemEffChangeModelLinkedWithTable4.Checked)
            {
                // Show in Game needs the models linked with Table 4 (effect models like doors) -> switched on automatically
                toolStripMenuItemEffChangeModelLinkedWithTable4.Checked = true;
                Globals.EFF_ChangeModelLinkedWithTable4 = true;
                treeViewObjs.Refresh();
            }
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideEffScreen_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideEffScreen.Checked = !toolStripMenuItemHideEffScreen.Checked;
            Globals.EffHideScreen = toolStripMenuItemHideEffScreen.Checked;
            glControl.Invalidate();
        }

        private ToolStripMenuItem toolStripMenuItemEffPlayback;

        private void toolStripMenuItemEffPlayback_Click(object sender, EventArgs e)
        {
            toolStripMenuItemEffPlayback.Checked = !toolStripMenuItemEffPlayback.Checked;
            Re4QuadExtremeEditor.src.Class.Re4Eff.EffPlayback.On = toolStripMenuItemEffPlayback.Checked;
            glControl.Invalidate();
        }

        private void toolStripMenuItemAnimateEff_Click(object sender, EventArgs e)
        {
            toolStripMenuItemAnimateEff.Checked = !toolStripMenuItemAnimateEff.Checked;
            Globals.EffAnimate = toolStripMenuItemAnimateEff.Checked;
            glControl.Invalidate();
        }

        private void toolStripMenuItemEffChangeModelLinkedWithTable4_Click(object sender, EventArgs e)
        {
            toolStripMenuItemEffChangeModelLinkedWithTable4.Checked = !toolStripMenuItemEffChangeModelLinkedWithTable4.Checked;
            Globals.EFF_ChangeModelLinkedWithTable4 = toolStripMenuItemEffChangeModelLinkedWithTable4.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideExtraExceptWarpDoor_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideExtraExceptWarpDoor.Checked = !toolStripMenuItemHideExtraExceptWarpDoor.Checked;
            Globals.HideExtraExceptWarpDoor = toolStripMenuItemHideExtraExceptWarpDoor.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemHideOnlyWarpDoor_Click(object sender, EventArgs e)
        {
            toolStripMenuItemHideOnlyWarpDoor.Checked = !toolStripMenuItemHideOnlyWarpDoor.Checked;
            Globals.RenderExtraWarpDoor = !toolStripMenuItemHideOnlyWarpDoor.Checked;
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNodeDisplayNameInHex_Click(object sender, EventArgs e)
        {
            toolStripMenuItemNodeDisplayNameInHex.Checked = !toolStripMenuItemNodeDisplayNameInHex.Checked;
            Globals.TreeNodeRenderHexValues = toolStripMenuItemNodeDisplayNameInHex.Checked;
            // Font is intentionally NOT switched here anymore (was: Courier New for hex,
            // Segoe UI for text) - swapping between a monospace and a proportional font
            // changes every node's width/spacing at once, which reads as the whole tree
            // "flickering"/looking unstable on every toggle. Keeping one fixed font avoids
            // that entirely; only the node text content still changes with this setting.
            treeViewObjs.Refresh();
        }

        /// <summary>
        /// View > Light Options > Show In game: lights the room with the LIT group (cut) the same way the game does.
        /// The room re-bakes itself on the next frame; it also follows the LIT group / entry you select in the tree
        /// and any edit made to that group's lights.
        /// </summary>
        private void toolStripMenuItemShowInGameLight_Click(object sender, EventArgs e)
        {
            toolStripMenuItemShowInGameLight.Checked = !toolStripMenuItemShowInGameLight.Checked;
            Globals.LightShowInGame = toolStripMenuItemShowInGameLight.Checked;
            glControl.Invalidate();
        }

        /// <summary>
        /// View > Light Options > Animate Lights: while Show In Game is on, the lights of the group that use the attributes
        /// Flicker, Wave, Spot Rotate, Path, Fade, Shine, Aim At Enemy or Fade Out are played (see LitAnimator). Off = the static light of the file.
        /// </summary>
        private void toolStripMenuItemAnimateLights_Click(object sender, EventArgs e)
        {
            toolStripMenuItemAnimateLights.Checked = !toolStripMenuItemAnimateLights.Checked;
            Globals.LightAnimate = toolStripMenuItemAnimateLights.Checked;
            glControl.Invalidate();
        }

        /// <summary>View > Light Options > Show Blur, Focus And Contrast: see LitScreenFilter. They belong to Show In Game, so it is turned on too.</summary>
        private void toolStripMenuItemLitScreenFilter_Click(object sender, EventArgs e)
        {
            toolStripMenuItemLitScreenFilter.Checked = !toolStripMenuItemLitScreenFilter.Checked;
            Globals.LitScreenFilter = toolStripMenuItemLitScreenFilter.Checked;
            if (Globals.LitScreenFilter && !Globals.LightShowInGame && !restoringShowOptions) toolStripMenuItemShowInGameLight.Checked = Globals.LightShowInGame = true;
            glControl.Invalidate();
        }

        /// <summary>
        /// View > SMX Options > Enable Swing And rot And Tex movement: plays what the SMX records do only in the game
        /// (mode 1 = rotation, mode 2 = swing, texture movement) on the objects of the room.
        /// </summary>
        private void toolStripMenuItemEnableSmxMotion_Click(object sender, EventArgs e)
        {
            toolStripMenuItemEnableSmxMotion.Checked = !toolStripMenuItemEnableSmxMotion.Checked;
            Globals.SmxEnableMotion = toolStripMenuItemEnableSmxMotion.Checked;
            if (Globals.SmxEnableMotion && DataBase.FileSMX == null) ShowEditStatus(Lang.T("Open the SMX of the room to see its objects move."));
            glControl.Invalidate();
        }

        /// <summary>
        /// View > SMX Options > Light this Object / Don't light this object: sets or clears, in the LightSwitch of the selected
        /// SMX record(s), the bit of the LIT light that was selected last (bit n = light with order number n of the group
        /// that lights the room, the same numbering as the LightSwitch '...' window).
        /// </summary>
        private void SetSmxRecordLit(bool lit)
        {
            List<ushort> ids = new List<ushort>();
            if (DataBase.FileSMX != null && DataBase.NodeSMX != null)
            {
                foreach (TreeNode n in DataBase.SelectedNodes.Values)
                {
                    Object3D o = n as Object3D;
                    if (o != null && o.Parent == DataBase.NodeSMX && o.ObjLineRef < DataBase.FileSMX.Entries.Count) ids.Add(o.ObjLineRef);
                }
            }
            if (ids.Count == 0)
            {
                MessageBox.Show(Lang.GetText(eLang.SmxLightObjectNoSmx), Lang.GetText(eLang.SmxLightSwitchTitle), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            int bit;
            if (!Re4QuadExtremeEditor.src.Class.Re4Lit.LitSceneBuilder.TryGetSelectedLightBit(out bit))
            {
                MessageBox.Show(Lang.GetText(eLang.SmxLightObjectNoLight), Lang.GetText(eLang.SmxLightSwitchTitle), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            for (int i = 0; i < ids.Count; i++) DataBase.FileSMX.Entries[ids[i]].SetLightBit(bit, lit);
            FileManager.ApplySmxToRoom();
            glControl.Invalidate();
            propertyGridObjs.Refresh();
            treeViewObjs.Refresh();
        }

        private void toolStripMenuItemSmxLightThisObject_Click(object sender, EventArgs e) { using (UndoManager.Track(new[] { GroupType.SMX })) SetSmxRecordLit(true); }

        private void toolStripMenuItemSmxDontLightThisObject_Click(object sender, EventArgs e) { using (UndoManager.Track(new[] { GroupType.SMX })) SetSmxRecordLit(false); }

        private void toolStripMenuItemRefresh_Click(object sender, EventArgs e)
        {
            glControl.Invalidate();
            treeViewObjs.Refresh();
            propertyGridObjs.Refresh();
            glControl.Update(); // Needed after calling propertyGridObjs.Refresh();
        }

        private void toolStripMenuItemResetCamera_Click(object sender, EventArgs e)
        {
            cameraMove.ResetCamera();
        }

        /// <summary>
        /// "Move to the Camera": moves every currently selected object (regardless of file type
        /// - ESL, ITA, AEV, EAR, SAR, EMI, ESE, DSE, FSE, LIT, EtcModel, Special, EFFBLOB...) so
        /// it lands at the camera's current position, instead of moving the camera to the object
        /// (which "Reset Camera"/orbit already does the other way around).
        /// </summary>
        private void toolStripMenuItemMoveToCamera_Click(object sender, EventArgs e)
        {
            MoveObj.MoveSelectedObjectsToCamera(camera);
            updateGL();
            UpdatePropertyGrid();
        }

        /// <summary>
        /// "Move to 0 Pos" (F9): puts every selected object (any file type) at the coordinates 0, 0, 0.
        /// </summary>
        private void toolStripMenuItemMoveToZero_Click(object sender, EventArgs e)
        {
            MoveObj.MoveSelectedObjectsToZero();
            updateGL();
            UpdatePropertyGrid();
        }

        /// <summary>Camera pose for the lights that "Type 6 to Camera" tied to the camera: { position, look direction } in render units.</summary>
        // The room lighting is re-baked every time the pose changes, which is expensive: the pose is refreshed at most
        // 6 times per second and only when the camera really moved / turned, so the editor does not lose frames.
        private OpenTK.Vector3[] litCameraPoseCache;
        private readonly System.Diagnostics.Stopwatch litCameraPoseClock = System.Diagnostics.Stopwatch.StartNew();
        private long litCameraPoseLastMs = -1000;

        private OpenTK.Vector3[] GetCameraPoseForLit()
        {
            long now = litCameraPoseClock.ElapsedMilliseconds;
            if (litCameraPoseCache != null && now - litCameraPoseLastMs < 160) return litCameraPoseCache;
            litCameraPoseLastMs = now;

            OpenTK.Vector3 front = camera.isOrbitCamera() ? (camera.LookAt - camera.Position) : camera.Front;
            if (front.LengthSquared < 1e-8f) front = OpenTK.Vector3.UnitZ;
            front.Normalize();
            OpenTK.Vector3 pos = camera.Position;
            if (litCameraPoseCache != null
                && (litCameraPoseCache[0] - pos).LengthSquared < 0.0004f      // moved less than 0.02 units
                && (litCameraPoseCache[1] - front).LengthSquared < 0.0004f)   // turned less than ~1 degree
            {
                return litCameraPoseCache;
            }
            litCameraPoseCache = new OpenTK.Vector3[] { pos, front };
            return litCameraPoseCache;
        }

        /// <summary>Light Options > Type 6 to Camera: choose the type 6 LIT lights that follow the camera in Show In Game.</summary>
        private void toolStripMenuItemLitType6ToCamera_Click(object sender, EventArgs e)
        {
            var lights = new List<KeyValuePair<ushort, string>>();
            var lit = DataBase.FileLIT;
            if (lit != null && lit.GetRe4Version == Re4Version.UHD)
            {
                foreach (var kv in lit.LightEntrys.GroupConnection.OrderBy(x => x.Value.GroupOrderID).ThenBy(x => x.Value.EntryOrderID))
                {
                    byte[] line;
                    if (!lit.LightEntrys.Lines.TryGetValue(kv.Key, out line) || line == null || line.Length < 2 || line[1] != 6) continue;
                    lights.Add(new KeyValuePair<ushort, string>(kv.Key, string.Format(Lang.GetText(eLang.LitType6CameraItemFormat), kv.Value.GroupOrderID, kv.Value.EntryOrderID, kv.Key)));
                }
            }

            using (var form = new Re4QuadExtremeEditor.src.Forms.LitCameraLightsForm(lights, Re4QuadExtremeEditor.src.Class.Re4Lit.LitSceneBuilder.CameraBoundLights))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                var bound = Re4QuadExtremeEditor.src.Class.Re4Lit.LitSceneBuilder.CameraBoundLights;
                bound.Clear();
                foreach (ushort id in form.CheckedIds) bound.Add(id);
                updateGL();
            }
        }

        /// <summary>"Set the rot 0" (Ctrl+F9): resets the rotation of the selected objects to 0.</summary>
        private void toolStripMenuItemSetRotZero_Click(object sender, EventArgs e)
        {
            MoveObj.SetSelectedObjectsRotationToZero();
            updateGL();
            UpdatePropertyGrid();
        }

        /// <summary>
        /// "Move With the Camera" (toggle, right under "Move to the Camera"): while checked, the
        /// selected objects are attached to the camera and follow it as it moves/turns (see
        /// MoveObj.BeginMoveWithCamera). Unchecking detaches them and commits one undo entry.
        /// </summary>
        private void toolStripMenuItemMoveWithCamera_CheckedChanged(object sender, EventArgs e)
        {
            if (toolStripMenuItemMoveWithCamera.Checked)
            {
                if (!MoveObj.BeginMoveWithCamera(camera))
                {
                    // nothing selected -> nothing to attach
                    toolStripMenuItemMoveWithCamera.Checked = false;
                }
            }
            else
            {
                MoveObj.EndMoveWithCamera();
                UpdatePropertyGrid();
            }
            glControl?.Invalidate();
        }

        #endregion



        #region Menu bar layout

        /// <summary>
        /// The menu bar (with "Select Room") could end up painted over / under the main split
        /// container: it relied purely on Dock + z-order (splitContainer1 Fill, menuStripMenu Top),
        /// and that order is not reliable on every runtime (Wine / Mono dock the controls in a
        /// different order, leaving only a sliver of the bar visible). The designer comment even
        /// said "bring the MenuStrip to front" but the call was never there. Now the split
        /// container is placed explicitly right below the bar (never docked), and the bar is
        /// brought to the front, so whatever the z-order does the bar can't be covered.
        /// </summary>
        private void FixMenuStripOverlap()
        {
            splitContainer1.Dock = DockStyle.None;
            menuStripMenu.Dock = DockStyle.Top;
            menuStripMenu.AutoSize = true;
            menuStripMenu.GripStyle = ToolStripGripStyle.Hidden;
            menuStripMenu.Stretch = true;

            menuStripMenu.SizeChanged += (s, e) => LayoutBelowMenuStrip();
            Resize += (s, e) => LayoutBelowMenuStrip();
            Shown += (s, e) => LayoutBelowMenuStrip();
            toolStripMenuItemSelectRoom.TextChanged += (s, e) => EnsureSelectRoomItemVisible();
            LayoutBelowMenuStrip();
        }

        /// <summary>
        /// "Select Room" must always be a real, visible, clickable item: never empty text (a
        /// blank translation left only a tiny clickable gap), never pushed to the overflow
        /// button, never disabled, and with enough padding to be seen.
        /// </summary>
        private void EnsureSelectRoomItemVisible()
        {
            ToolStripMenuItem it = toolStripMenuItemSelectRoom;
            if (string.IsNullOrWhiteSpace(it.Text))
            {
                it.Text = Lang.GetTextOr(eLang.SelectRoom, "Select Room");
            }
            it.Visible = !Globals.EditMapMode; // no rooms there
            it.Available = !Globals.EditMapMode;
            it.Enabled = true;
            it.AutoSize = true;
            it.DisplayStyle = ToolStripItemDisplayStyle.Text;
            it.Overflow = ToolStripItemOverflow.Never;
            it.Alignment = ToolStripItemAlignment.Left;
            it.Padding = new Padding(8, 0, 8, 0);
        }

        private void LayoutBelowMenuStrip()
        {
            EnsureSelectRoomItemVisible();
            // Menu bar always on top of everything else (the GL view is a native window that
            // can paint over siblings under Wine/Winlator), the main split container always below it.
            splitContainer1.SendToBack();
            menuStripMenu.BringToFront();
            int top = Math.Max(menuStripMenu.Bottom, menuStripMenu.Height);
            int bottom = ClientSize.Height - (editStatusStrip?.Height ?? 0);
            splitContainer1.SetBounds(0, top, ClientSize.Width, Math.Max(0, bottom - top));
        }

        #endregion

        #region SHD / BLK (static room objects / block-area streaming)

        // Menu items are built in code (inserted right after the EMI ones) instead of in the
        // Designer; the formats themselves live in File_SHD_Group / File_BLK_Group.
        private OpenFileDialog openFileDialogSHD, openFileDialogBLK;
        private SaveFileDialog saveFileDialogSHD, saveFileDialogBLK;
        private ToolStripMenuItem toolStripMenuItemOpenSHD, toolStripMenuItemSaveSHD, toolStripMenuItemSaveAsSHD, toolStripMenuItemClearSHD, toolStripMenuItemHideSHD;
        private ToolStripMenuItem toolStripMenuItemSaveAsAVL, toolStripMenuItemSaveAsSMX, toolStripMenuItemSaveAsCAM, toolStripMenuItemSaveAsRTP;
        private ToolStripMenuItem toolStripMenuItemOpenBLK, toolStripMenuItemSaveBLK, toolStripMenuItemSaveAsBLK, toolStripMenuItemClearBLK, toolStripMenuItemHideBLK;

        private ToolStripMenuItem InsertMenuItemAfter(ToolStripItem anchor, string name, eLang textKey, EventHandler click)
        {
            ToolStripMenuItem item = anchor?.Owner == toolStripMenuItemSave.DropDown
                ? (ToolStripMenuItem)new Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem() : new ToolStripMenuItem();
            item.Name = name;
            item.Text = Lang.GetText(textKey);
            item.Click += click;
            if (anchor != null && anchor.Owner != null)
            {
                anchor.Owner.Items.Insert(anchor.Owner.Items.IndexOf(anchor) + 1, item);
            }
            return item;
        }

        // ===== OSD (Discard Items) - a normal file type available to everyone =====

        private OpenFileDialog openFileDialogOSD;
        private SaveFileDialog saveFileDialogOSD;
        private ToolStripMenuItem toolStripMenuItemOpenOSD, toolStripMenuItemSaveOSD, toolStripMenuItemSaveAsOSD, toolStripMenuItemClearOSD, toolStripMenuItemHideOSD;

        private void InitOsdMenus()
        {
            treeViewObjs.Nodes.Add(DataBase.NodeOSD);

            openFileDialogOSD = new OpenFileDialog { DefaultExt = "OSD", Filter = "OSD File|*.OSD|All files|*.*", Title = Lang.T("Open Discard Items OSD File") };
            saveFileDialogOSD = new SaveFileDialog { DefaultExt = "OSD", Filter = "OSD File|*.OSD", Title = Lang.T("Save Discard Items OSD File") };
            openFileDialogOSD.FileOk += (s, e) => OpenFromDialog(openFileDialogOSD, e, "OSD");
            saveFileDialogOSD.FileOk += (s, e) => SaveFromDialog(saveFileDialogOSD, e, FileManager.SaveFileOSD, p => Globals.FilePathOSD = p);

            toolStripMenuItemOpenOSD = InsertMenuItemAfterText(toolStripMenuItemOpenBLK, "toolStripMenuItemOpenOSD", Lang.T("Open Discard Items OSD File"), (s, e) => { SetInitialDirectory(openFileDialogOSD, "OSD"); openFileDialogOSD.ShowDialog(); });
            toolStripMenuItemSaveOSD = InsertMenuItemAfterText(toolStripMenuItemSaveBLK, "toolStripMenuItemSaveOSD", Lang.T("Save Discard Items OSD File"), (s, e) => SaveNewFormat(DataBase.FileOSD != null, Globals.FilePathOSD, FileManager.SaveFileOSD, saveFileDialogOSD, "OSD"));
            toolStripMenuItemSaveAsOSD = InsertMenuItemAfterText(toolStripMenuItemSaveAsBLK, "toolStripMenuItemSaveAsOSD", Lang.T("Save As Discard Items OSD File"), (s, e) => SaveNewFormatAs(DataBase.FileOSD != null, Globals.FilePathOSD, saveFileDialogOSD, "OSD"));
            toolStripMenuItemClearOSD = InsertMenuItemAfterText(toolStripMenuItemClearBLK, "toolStripMenuItemClearOSD", Lang.T("Clear Discard Items OSD List"), (s, e) => ClearOsdFile());
            toolStripMenuItemHideOSD = InsertMenuItemAfterText(toolStripMenuItemHideBLK, "toolStripMenuItemHideOSD", Lang.T("Hide Discard Items .OSD"), (s, e) => { Globals.RenderFileOSD = !toolStripMenuItemHideOSD.Checked; treeViewObjs.Invalidate(); });
            toolStripMenuItemHideOSD.CheckOnClick = true;
        }

        private void ClearOsdFile()
        {
            if (DataBase.FileOSD == null) return;
            PushClearUndoSnapshot();
            FileManager.ClearOSD();
            Globals.FilePathOSD = null;
            propertyGridObjs.SelectedObject = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        // ===== SLD (Slide System) - hidden: only exists when config "Name" holds the secret key =====

        private OpenFileDialog openFileDialogSLD;
        private SaveFileDialog saveFileDialogSLD;
        private ToolStripMenuItem toolStripMenuItemOpenSLD, toolStripMenuItemSaveSLD, toolStripMenuItemSaveAsSLD, toolStripMenuItemClearSLD, toolStripMenuItemHideSLD, toolStripMenuItemShowSLDTarget;

        private ToolStripMenuItem InsertMenuItemAfterText(ToolStripItem anchor, string name, string text, EventHandler click)
        {
            ToolStripMenuItem item = anchor?.Owner == toolStripMenuItemSave.DropDown
                ? (ToolStripMenuItem)new Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem() : new ToolStripMenuItem();
            item.Name = name;
            item.Text = text;
            item.Click += click;
            if (anchor != null && anchor.Owner != null)
            {
                anchor.Owner.Items.Insert(anchor.Owner.Items.IndexOf(anchor) + 1, item);
            }
            return item;
        }

        /// <summary>
        /// SLD behaves like any other file (tree group, Open / Save / Save As / Clear / Hide, property grid,
        /// 3D view with the NNNN.BIN + NNNN.TPL model next to the file) but NOTHING of it exists unless
        /// the hidden config value Name is a secret key: no tree group, no menu items, no drag and drop.
        /// </summary>
        private void InitSldMenus()
        {
            if (!SldPreview.Unlocked) { return; }

            treeViewObjs.Nodes.Add(DataBase.NodeSLD);

            openFileDialogSLD = new OpenFileDialog { DefaultExt = "SLD", Filter = "SLD File|*.SLD|All files|*.*", Title = Lang.T("Open Sliding System SLD File (UHD)") };
            saveFileDialogSLD = new SaveFileDialog { DefaultExt = "SLD", Filter = "SLD File|*.SLD", Title = Lang.T("Save Sliding System SLD File") };
            openFileDialogSLD.FileOk += (s, e) => OpenFromDialog(openFileDialogSLD, e, "SLD");
            saveFileDialogSLD.FileOk += (s, e) => SaveFromDialog(saveFileDialogSLD, e, FileManager.SaveFileSLD, p => Globals.FilePathSLD = p);

            toolStripMenuItemOpenSLD = InsertMenuItemAfterText(toolStripMenuItemOpenBLK, "toolStripMenuItemOpenSLD", Lang.T("Open Sliding System SLD File (UHD)"), (s, e) => { SetInitialDirectory(openFileDialogSLD, "SLD"); openFileDialogSLD.ShowDialog(); });
            toolStripMenuItemSaveSLD = InsertMenuItemAfterText(toolStripMenuItemSaveBLK, "toolStripMenuItemSaveSLD", Lang.T("Save Sliding System SLD File"), (s, e) => SaveNewFormat(DataBase.FileSLD != null, Globals.FilePathSLD, FileManager.SaveFileSLD, saveFileDialogSLD, "SLD"));
            toolStripMenuItemSaveAsSLD = InsertMenuItemAfterText(toolStripMenuItemSaveAsBLK, "toolStripMenuItemSaveAsSLD", Lang.T("Save As Sliding System SLD File"), (s, e) => SaveNewFormatAs(DataBase.FileSLD != null, Globals.FilePathSLD, saveFileDialogSLD, "SLD"));
            toolStripMenuItemClearSLD = InsertMenuItemAfterText(toolStripMenuItemClearBLK, "toolStripMenuItemClearSLD", Lang.T("Clear Sliding System SLD List"), (s, e) => ClearSldFile());
            toolStripMenuItemHideSLD = InsertMenuItemAfterText(toolStripMenuItemHideBLK, "toolStripMenuItemHideSLD", Lang.T("Hide Sliding System .SLD"), (s, e) => { Globals.RenderFileSLD = !toolStripMenuItemHideSLD.Checked; glControl.Invalidate(); treeViewObjs.Invalidate(); });
            toolStripMenuItemHideSLD.CheckOnClick = true;
            toolStripMenuItemShowSLDTarget = InsertMenuItemAfterText(toolStripMenuItemHideSLD, "toolStripMenuItemShowSLDTarget", Lang.T("Show SLD target model"), (s, e) => { SldPreview.ShowTarget = toolStripMenuItemShowSLDTarget.Checked; glControl.Invalidate(); });
            toolStripMenuItemShowSLDTarget.CheckOnClick = true;
            toolStripMenuItemShowSLDTarget.Checked = SldPreview.ShowTarget;

            // View > SLD Options
            ToolStripMenuItem sldOptions = new ToolStripMenuItem { Name = "toolStripMenuItemSldOptions", Text = Lang.T("SLD Options") };
            ToolStripMenuItem playMove = new ToolStripMenuItem { Name = "toolStripMenuItemSldPlayMove", Text = Lang.T("Show How move in Game"), CheckOnClick = true };
            ToolStripMenuItem playSwing = new ToolStripMenuItem { Name = "toolStripMenuItemSldPlaySwing", Text = Lang.T("Show Swing"), CheckOnClick = true };
            playMove.Click += (s, e) => { SldPreview.SetPlayMove(playMove.Checked); glControl.Invalidate(); };
            playSwing.Click += (s, e) => { SldPreview.SetPlaySwing(playSwing.Checked); glControl.Invalidate(); };
            ToolStripMenuItem editTarget = new ToolStripMenuItem { Name = "toolStripMenuItemSldEditTarget", Text = Lang.T("Change To the Target"), CheckOnClick = true };
            editTarget.Click += (s, e) =>
            {
                SldPreview.EditTarget = editTarget.Checked;
                if (editTarget.Checked) { SldPreview.ShowTarget = true; toolStripMenuItemShowSLDTarget.Checked = true; }
                propertyGridObjs.Refresh();
                glControl.Invalidate();
            };
            sldOptions.DropDownItems.Add(editTarget);
            sldOptions.DropDownItems.Add(playMove);
            sldOptions.DropDownItems.Add(playSwing);
            int viewAt = toolStripMenuItemView.DropDownItems.IndexOf(toolStripMenuItemSubMenuSmxOptions);
            toolStripMenuItemView.DropDownItems.Insert(viewAt >= 0 ? viewAt + 1 : toolStripMenuItemView.DropDownItems.Count, sldOptions);
        }

        private void ClearSldFile()
        {
            if (DataBase.FileSLD == null) return;
            PushClearUndoSnapshot();
            FileManager.ClearSLD();
            Globals.FilePathSLD = null;
            propertyGridObjs.SelectedObject = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void InitShdBlkMenus()
        {
            openFileDialogSHD = new OpenFileDialog { DefaultExt = "SHD", Filter = "SHD File|*.SHD|All files|*.*", Title = Lang.GetText(eLang.toolStripMenuItemOpenSHD) };
            openFileDialogBLK = new OpenFileDialog { DefaultExt = "BLK", Filter = "BLK File|*.BLK|All files|*.*", Title = Lang.GetText(eLang.toolStripMenuItemOpenBLK) };
            saveFileDialogSHD = new SaveFileDialog { DefaultExt = "SHD", Filter = "SHD File|*.SHD", Title = Lang.GetText(eLang.toolStripMenuItemSaveSHD) };
            saveFileDialogBLK = new SaveFileDialog { DefaultExt = "BLK", Filter = "BLK File|*.BLK", Title = Lang.GetText(eLang.toolStripMenuItemSaveBLK) };
            openFileDialogSHD.FileOk += (s, e) => OpenFromDialog(openFileDialogSHD, e, "SHD");
            openFileDialogBLK.FileOk += (s, e) => OpenFromDialog(openFileDialogBLK, e, "BLK");
            saveFileDialogSHD.FileOk += (s, e) => SaveFromDialog(saveFileDialogSHD, e, FileManager.SaveFileSHD, p => Globals.FilePathSHD = p);
            saveFileDialogBLK.FileOk += (s, e) => SaveFromDialog(saveFileDialogBLK, e, FileManager.SaveFileBLK, p => Globals.FilePathBLK = p);

            toolStripMenuItemOpenSHD = InsertMenuItemAfter(toolStripMenuItemOpenEMI, "toolStripMenuItemOpenSHD", eLang.toolStripMenuItemOpenSHD, (s, e) => { SetInitialDirectory(openFileDialogSHD, "SHD"); openFileDialogSHD.ShowDialog(); });
            toolStripMenuItemOpenBLK = InsertMenuItemAfter(toolStripMenuItemOpenSHD, "toolStripMenuItemOpenBLK", eLang.toolStripMenuItemOpenBLK, (s, e) => { SetInitialDirectory(openFileDialogBLK, "BLK"); openFileDialogBLK.ShowDialog(); });
            toolStripMenuItemSaveSHD = InsertMenuItemAfter(toolStripMenuItemSaveEMI, "toolStripMenuItemSaveSHD", eLang.toolStripMenuItemSaveSHD, (s, e) => SaveNewFormat(DataBase.FileSHD != null, Globals.FilePathSHD, FileManager.SaveFileSHD, saveFileDialogSHD, "SHD"));
            toolStripMenuItemSaveBLK = InsertMenuItemAfter(toolStripMenuItemSaveSHD, "toolStripMenuItemSaveBLK", eLang.toolStripMenuItemSaveBLK, (s, e) => SaveNewFormat(DataBase.FileBLK != null, Globals.FilePathBLK, FileManager.SaveFileBLK, saveFileDialogBLK, "BLK"));
            toolStripMenuItemSaveAsSHD = InsertMenuItemAfter(toolStripMenuItemSaveAsEMI, "toolStripMenuItemSaveAsSHD", eLang.toolStripMenuItemSaveAsSHD, (s, e) => SaveNewFormatAs(DataBase.FileSHD != null, Globals.FilePathSHD, saveFileDialogSHD, "SHD"));
            toolStripMenuItemSaveAsBLK = InsertMenuItemAfter(toolStripMenuItemSaveAsSHD, "toolStripMenuItemSaveAsBLK", eLang.toolStripMenuItemSaveAsBLK, (s, e) => SaveNewFormatAs(DataBase.FileBLK != null, Globals.FilePathBLK, saveFileDialogBLK, "BLK"));
            ToolStripItem lastSaveAs = toolStripMenuItemSaveAsBLK;
            lastSaveAs = toolStripMenuItemSaveAsAVL = InsertMenuItemAfter(lastSaveAs, "toolStripMenuItemSaveAsAVL", eLang.toolStripMenuItemSaveAsAVL, (s, e) => ShowSaveAs(saveFileDialogAVL, Globals.FilePathAVL, "AVL"));
            lastSaveAs = toolStripMenuItemSaveAsSMX = InsertMenuItemAfter(lastSaveAs, "toolStripMenuItemSaveAsSMX", eLang.toolStripMenuItemSaveAsSMX, (s, e) => ShowSaveAs(saveFileDialogSMX, Globals.FilePathSMX, "SMX"));
            lastSaveAs = toolStripMenuItemSaveAsCAM = InsertMenuItemAfter(lastSaveAs, "toolStripMenuItemSaveAsCAM", eLang.toolStripMenuItemSaveAsCAM, (s, e) => ShowSaveAs(saveFileDialogCAM, Globals.FilePathCAM, "CAM"));
            toolStripMenuItemSaveAsRTP = InsertMenuItemAfter(lastSaveAs, "toolStripMenuItemSaveAsRTP", eLang.toolStripMenuItemSaveAsRTP, (s, e) => ShowSaveAs(saveFileDialogRTP, Globals.FilePathRTP, "RTP"));
            toolStripMenuItemClearSHD = InsertMenuItemAfter(toolStripMenuItemClearEMI, "toolStripMenuItemClearSHD", eLang.toolStripMenuItemClearSHD, (s, e) => ClearNewFormat(true));
            toolStripMenuItemClearBLK = InsertMenuItemAfter(toolStripMenuItemClearSHD, "toolStripMenuItemClearBLK", eLang.toolStripMenuItemClearBLK, (s, e) => ClearNewFormat(false));

            // Hide options (checked = hidden)
            toolStripMenuItemHideSHD = InsertMenuItemAfter(toolStripMenuItemHideEMI, "toolStripMenuItemHideSHD", eLang.toolStripMenuItemHideSHD, (s, e) => { Globals.RenderFileSHD = !toolStripMenuItemHideSHD.Checked; glControl.Invalidate(); treeViewObjs.Invalidate(); });
            toolStripMenuItemHideBLK = InsertMenuItemAfter(toolStripMenuItemHideSHD, "toolStripMenuItemHideBLK", eLang.toolStripMenuItemHideBLK, (s, e) => { Globals.RenderFileBLK = !toolStripMenuItemHideBLK.Checked; glControl.Invalidate(); treeViewObjs.Invalidate(); });
            toolStripMenuItemHideSHD.CheckOnClick = true;
            toolStripMenuItemHideBLK.CheckOnClick = true;
        }

        private void SaveNewFormat(bool loaded, string path, Action<FileStream> save, SaveFileDialog dlg, string type)
        {
            if (!loaded) { MessageBox.Show(string.Format(Lang.GetText(eLang.NewFormatNoFileLoaded), type)); return; }
            SaveNewAgeFile(path, save, dlg, type);
        }

        private void SaveNewFormatAs(bool loaded, string path, SaveFileDialog dlg, string type)
        {
            if (!loaded) { MessageBox.Show(string.Format(Lang.GetText(eLang.NewFormatNoFileLoaded), type)); return; }
            ShowSaveAs(dlg, path, type);
        }

        /// <summary>Clears the SHD (true) or BLK (false) list; undoable like every other Clear.</summary>
        private void ClearNewFormat(bool shd)
        {
            if (shd ? DataBase.FileSHD == null : DataBase.FileBLK == null) return;
            PushClearUndoSnapshot();
            if (shd) { FileManager.ClearSHD(); Globals.FilePathSHD = null; }
            else { FileManager.ClearBLK(); Globals.FilePathBLK = null; }
            propertyGridObjs.SelectedObject = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        /// <summary>Duplicates the entry behind a SHD/BLK node (new entry appended at the end of its table); null at the limit.</summary>
        private Object3D DuplicateShdBlkNode(Object3D item)
        {
            INodeChangeAmount parent = item.Parent as INodeChangeAmount;
            if (parent == null || parent.ChangeAmountMethods == null) return null;

            Dictionary<ushort, byte[]> table = null;
            switch (item.Group)
            {
                case GroupType.SHD:
                    if (DataBase.FileSHD == null || DataBase.FileSHD.Lines.Count >= Consts.AmountLimitSHD) return null;
                    table = DataBase.FileSHD.Lines; break;
                case GroupType.BLK_CONNECT:
                    if (DataBase.FileBLK == null || DataBase.FileBLK.Connect.Count >= 32) return null; // block sets are one 32-bit word in the engine
                    table = DataBase.FileBLK.Connect; break;
                case GroupType.BLK_AREA:
                    if (DataBase.FileBLK == null || DataBase.FileBLK.AreaInfo.Count >= 127) return null; // AreaNo is a signed byte
                    table = DataBase.FileBLK.AreaInfo; break;
                case GroupType.BLK_VOLUME:
                    if (DataBase.FileBLK == null || DataBase.FileBLK.Volume.Count >= Consts.AmountLimitBLKVolume) return null;
                    table = DataBase.FileBLK.Volume; break;
                default: return null;
            }
            if (!table.ContainsKey(item.ObjLineRef)) return null;

            ushort newId = parent.ChangeAmountMethods.AddNewLineID();
            Array.Copy(table[item.ObjLineRef], table[newId], table[newId].Length);
            Object3D n = Object3D.CreateNewInstance(item.Group, newId);
            ((TreeNode)item.Parent).Nodes.Add(n);
            return n;
        }

        #endregion



        #region SAT / EAT (collision)

        private OpenFileDialog openFileDialogSAT, openFileDialogEAT;
        private SaveFileDialog saveFileDialogSAT, saveFileDialogEAT;
        private ToolStripMenuItem toolStripMenuItemOpenSAT, toolStripMenuItemSaveSAT, toolStripMenuItemSaveAsSAT, toolStripMenuItemClearSAT, toolStripMenuItemHideSAT;
        private ToolStripMenuItem toolStripMenuItemOpenEAT, toolStripMenuItemSaveEAT, toolStripMenuItemSaveAsEAT, toolStripMenuItemClearEAT, toolStripMenuItemHideEAT;
        private ToolStripMenuItem toolStripMenuItemCollisionOptions, toolStripMenuItemCollisionShowOrientation, toolStripMenuItemCollisionFlip, toolStripMenuItemCollisionWeld;

        private void InitCollisionMenus()
        {
            openFileDialogSAT = new OpenFileDialog { DefaultExt = "SAT", Filter = "SAT File|*.SAT|All files|*.*", Title = Lang.GetText(eLang.toolStripMenuItemOpenSAT) };
            openFileDialogEAT = new OpenFileDialog { DefaultExt = "EAT", Filter = "EAT File|*.EAT|All files|*.*", Title = Lang.GetText(eLang.toolStripMenuItemOpenEAT) };
            saveFileDialogSAT = new SaveFileDialog { DefaultExt = "SAT", Filter = "SAT File|*.SAT", Title = Lang.GetText(eLang.toolStripMenuItemSaveSAT) };
            saveFileDialogEAT = new SaveFileDialog { DefaultExt = "EAT", Filter = "EAT File|*.EAT", Title = Lang.GetText(eLang.toolStripMenuItemSaveEAT) };
            openFileDialogSAT.FileOk += (s, e) => OpenFromDialog(openFileDialogSAT, e, "SAT");
            openFileDialogEAT.FileOk += (s, e) => OpenFromDialog(openFileDialogEAT, e, "EAT");
            saveFileDialogSAT.FileOk += (s, e) => SaveFromDialog(saveFileDialogSAT, e, FileManager.SaveFileSAT, p => Globals.FilePathSAT = p);
            saveFileDialogEAT.FileOk += (s, e) => SaveFromDialog(saveFileDialogEAT, e, FileManager.SaveFileEAT, p => Globals.FilePathEAT = p);

            toolStripMenuItemOpenSAT = InsertMenuItemAfter(toolStripMenuItemOpenBLK, "toolStripMenuItemOpenSAT", eLang.toolStripMenuItemOpenSAT, (s, e) => { SetInitialDirectory(openFileDialogSAT, "SAT"); openFileDialogSAT.ShowDialog(); });
            toolStripMenuItemOpenEAT = InsertMenuItemAfter(toolStripMenuItemOpenSAT, "toolStripMenuItemOpenEAT", eLang.toolStripMenuItemOpenEAT, (s, e) => { SetInitialDirectory(openFileDialogEAT, "EAT"); openFileDialogEAT.ShowDialog(); });
            toolStripMenuItemSaveSAT = InsertMenuItemAfter(toolStripMenuItemSaveBLK, "toolStripMenuItemSaveSAT", eLang.toolStripMenuItemSaveSAT, (s, e) => SaveNewFormat(DataBase.FileSAT != null, Globals.FilePathSAT, FileManager.SaveFileSAT, saveFileDialogSAT, "SAT"));
            toolStripMenuItemSaveEAT = InsertMenuItemAfter(toolStripMenuItemSaveSAT, "toolStripMenuItemSaveEAT", eLang.toolStripMenuItemSaveEAT, (s, e) => SaveNewFormat(DataBase.FileEAT != null, Globals.FilePathEAT, FileManager.SaveFileEAT, saveFileDialogEAT, "EAT"));
            toolStripMenuItemSaveAsSAT = InsertMenuItemAfter(toolStripMenuItemSaveAsBLK, "toolStripMenuItemSaveAsSAT", eLang.toolStripMenuItemSaveAsSAT, (s, e) => SaveNewFormatAs(DataBase.FileSAT != null, Globals.FilePathSAT, saveFileDialogSAT, "SAT"));
            toolStripMenuItemSaveAsEAT = InsertMenuItemAfter(toolStripMenuItemSaveAsSAT, "toolStripMenuItemSaveAsEAT", eLang.toolStripMenuItemSaveAsEAT, (s, e) => SaveNewFormatAs(DataBase.FileEAT != null, Globals.FilePathEAT, saveFileDialogEAT, "EAT"));
            toolStripMenuItemClearSAT = InsertMenuItemAfter(toolStripMenuItemClearBLK, "toolStripMenuItemClearSAT", eLang.toolStripMenuItemClearSAT, (s, e) => ClearCollisionFile(false));
            toolStripMenuItemClearEAT = InsertMenuItemAfter(toolStripMenuItemClearSAT, "toolStripMenuItemClearEAT", eLang.toolStripMenuItemClearEAT, (s, e) => ClearCollisionFile(true));
            toolStripMenuItemHideSAT = InsertMenuItemAfter(toolStripMenuItemHideBLK, "toolStripMenuItemHideSAT", eLang.toolStripMenuItemHideSAT, (s, e) => { Globals.RenderFileSAT = !toolStripMenuItemHideSAT.Checked; glControl.Invalidate(); treeViewObjs.Invalidate(); });
            toolStripMenuItemHideEAT = InsertMenuItemAfter(toolStripMenuItemHideSAT, "toolStripMenuItemHideEAT", eLang.toolStripMenuItemHideEAT, (s, e) => { Globals.RenderFileEAT = !toolStripMenuItemHideEAT.Checked; glControl.Invalidate(); treeViewObjs.Invalidate(); });
            toolStripMenuItemHideSAT.CheckOnClick = true;
            toolStripMenuItemHideEAT.CheckOnClick = true;
            // View > Collision Options
            toolStripMenuItemCollisionOptions = new ToolStripMenuItem { Name = "toolStripMenuItemCollisionOptions", Text = Lang.GetText(eLang.toolStripMenuItemCollisionOptions) };
            toolStripMenuItemCollisionShowOrientation = new ToolStripMenuItem { Name = "toolStripMenuItemCollisionShowOrientation", Text = Lang.GetText(eLang.toolStripMenuItemCollisionShowOrientation), CheckOnClick = true, Checked = Globals.CollisionShowOrientation };
            toolStripMenuItemCollisionShowOrientation.Click += (s, e) => { Globals.CollisionShowOrientation = toolStripMenuItemCollisionShowOrientation.Checked; glControl.Invalidate(); };
            toolStripMenuItemCollisionFlip = new ToolStripMenuItem { Name = "toolStripMenuItemCollisionFlip", Text = Lang.GetText(eLang.toolStripMenuItemCollisionFlip) };
            toolStripMenuItemCollisionFlip.Click += (s, e) => { using (UndoManager.TrackSelected()) CollisionFlipSelected(); };
            toolStripMenuItemCollisionWeld = new ToolStripMenuItem { Name = "toolStripMenuItemCollisionWeld", Text = Lang.GetText(eLang.toolStripMenuItemCollisionWeld) };
            toolStripMenuItemCollisionWeld.Click += (s, e) => { using (UndoManager.TrackSelected()) CollisionWeldSelected(); };
            toolStripMenuItemCollisionOptions.DropDownItems.AddRange(new ToolStripItem[] { toolStripMenuItemCollisionShowOrientation, toolStripMenuItemCollisionFlip, toolStripMenuItemCollisionWeld });
            InitCollisionCornerMenus();
            int atView = toolStripMenuItemView.DropDownItems.IndexOf(toolStripMenuItemSubMenuSmxOptions);
            toolStripMenuItemView.DropDownItems.Insert(atView >= 0 ? atView + 1 : toolStripMenuItemView.DropDownItems.Count, toolStripMenuItemCollisionOptions);
        }

        private void ClearCollisionFile(bool eat)
        {
            if (eat ? DataBase.FileEAT == null : DataBase.FileSAT == null) return;
            PushClearUndoSnapshot();
            if (eat) { FileManager.ClearEAT(); Globals.FilePathEAT = null; }
            else { FileManager.ClearSAT(); Globals.FilePathSAT = null; }
            propertyGridObjs.SelectedObject = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        /// <summary>Selected SAT / EAT face ids grouped by file.</summary>
        private List<ushort> SelectedCollisionIds(GroupType type)
        {
            List<ushort> ids = new List<ushort>();
            foreach (TreeNode n in DataBase.SelectedNodes.Values)
            {
                Object3D o = n as Object3D;
                if (o != null && o.Group == type) ids.Add(o.ObjLineRef);
            }
            return ids;
        }

        private void CollisionFlipSelected()
        {
            int count = 0;
            foreach (ushort id in SelectedCollisionIds(GroupType.SAT)) { DataBase.FileSAT.FlipFace(id); count++; }
            foreach (ushort id in SelectedCollisionIds(GroupType.EAT)) { DataBase.FileEAT.FlipFace(id); count++; }
            if (count == 0) { MessageBox.Show(Lang.GetText(eLang.CollisionNoFaceSelected)); return; }
            propertyGridObjs.Refresh();
            glControl.Invalidate();
        }

        private void CollisionWeldSelected()
        {
            int changed = 0, faces = 0;
            List<ushort> sat = SelectedCollisionIds(GroupType.SAT), eat = SelectedCollisionIds(GroupType.EAT);
            if (sat.Count > 0 && DataBase.FileSAT != null) { changed += DataBase.FileSAT.WeldFaces(sat, Consts.CollisionWeldTolerance); faces += sat.Count; }
            if (eat.Count > 0 && DataBase.FileEAT != null) { changed += DataBase.FileEAT.WeldFaces(eat, Consts.CollisionWeldTolerance); faces += eat.Count; }
            if (faces == 0) { MessageBox.Show(Lang.GetText(eLang.CollisionNoFaceSelected)); return; }
            propertyGridObjs.Refresh();
            glControl.Invalidate();
            MessageBox.Show(string.Format(Lang.GetText(eLang.CollisionWeldDone), changed, faces));
        }

        private Object3D DuplicateCollisionNode(Object3D item)
        {
            INodeChangeAmount parent = item.Parent as INodeChangeAmount;
            File_Collision_Group file = item.Group == GroupType.EAT ? DataBase.FileEAT : DataBase.FileSAT;
            if (parent == null || parent.ChangeAmountMethods == null || file == null) return null;
            if (file.Lines.Count >= Consts.AmountLimitCollision || !file.Lines.ContainsKey(item.ObjLineRef)) return null;

            ushort newId = parent.ChangeAmountMethods.AddNewLineID();
            Array.Copy(file.Lines[item.ObjLineRef], file.Lines[newId], File_Collision_Group.RecordSize);
            file.Touch();
            Object3D n = Object3D.CreateNewInstance(item.Group, newId);
            ((TreeNode)item.Parent).Nodes.Add(n);
            return n;
        }

        #endregion

        #region propertyGridObjs and TreeViewObjs

        private void updateGL() 
        {
            glControl.Invalidate();
        }

        private void UpdateCameraMatrix() 
        {
            camMtx = camera.GetViewMatrix();
        }

        public void UpdatePropertyGrid() 
        {
            propertyGridObjs.Refresh();
            glControl.Update(); // Needed after calling propertyGridObjs.Refresh();
        }

        public void UpdateTreeViewObjs()
        {
            InvalidateLinkedEntries();
            treeViewObjs.Refresh();
        }


        private void propertyGridObjs_Enter(object sender, EventArgs e)
        {
            InPropertyGrid = true;
        }

        /// <summary>
        /// PropertyGrid resets some of its internal colors (notably property/category label
        /// colors) whenever SelectedObject changes and new rows are created, which is why
        /// entries could still show up black even after DarkMode.Apply() was called once at
        /// startup. Re-applying here keeps every newly displayed row themed correctly.
        /// </summary>
        private void PropertyGridObjs_SelectedObjectsChanged(object sender, EventArgs e)
        {
            // Guard added: this event fires synchronously and immediately the first time
            // `propertyGridObjs.SelectedObject = none;` runs in the constructor, which is before
            // the form has a window Handle. BeginInvoke requires a created Handle - calling it
            // without one throws InvalidOperationException, and since this whole constructor
            // runs inside Program.cs's `try { Application.Run(...) } catch {}` (see that file's
            // comments), that exception was being swallowed with zero output: no error_log.txt
            // entry, no MessageBox, just an instant silent exit. This is what "crashes on launch
            // with no log" actually was. Skipping both BeginInvoke calls below until a Handle
            // exists avoids it; OnHandleCreated re-fires this method once one does, per below.
            if (!IsHandleCreated)
            {
                return;
            }

            // Retry hook: PropertyGrid's internal scrollable grid child (which owns
            // the actual native scrollbar) may not exist yet the first time this
            // fires from the constructor. It is guaranteed to exist by the time real
            // content gets selected, so re-apply the native theme here as well.
            DarkMode.RefreshNativeScrollbar(propertyGridObjs);

            // Deferred via BeginInvoke: applying these color changes synchronously inside
            // SelectedObjectsChanged forces the PropertyGrid to touch/rebuild its internal
            // GridItem/PropertyDescriptor collection while it may still be mid-transition
            // (e.g. during a PropertyGrid-internal copy/paste between two different selected
            // objects). That re-entrancy is suspected to be involved in the "Object reference
            // not set to an instance of an object" crash reported when pasting a Line byte[]
            // array from one object onto another (LIT Entry, ESAR/EAR/SAR, FSE, ESE, EMI,
            // EFFBLOB). Posting this as a separate message lets the grid finish its current
            // operation first.
            if (Globals.DarkMode)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    propertyGridObjs.BackColor = DarkMode.PropertyBack;
                    propertyGridObjs.ViewBackColor = DarkMode.PropertyBack;
                    propertyGridObjs.ViewForeColor = Color.White;
                    propertyGridObjs.LineColor = DarkMode.BorderColor;
                    propertyGridObjs.CategoryForeColor = DarkMode.AccentText;
                    propertyGridObjs.HelpBackColor = DarkMode.Shade(35);
                    propertyGridObjs.HelpForeColor = Color.White;
                });
            }
        }

        /// <summary>
        /// Once the form's window Handle exists (which PropertyGridObjs_SelectedObjectsChanged's
        /// guard above waits for), re-run it once so DarkMode colors for whatever was selected
        /// during the constructor (propertyGridObjs.SelectedObject = none) actually get applied -
        /// otherwise that first SelectedObjectsChanged firing was silently skipped and nothing
        /// would ever populate them.
        /// </summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            PropertyGridObjs_SelectedObjectsChanged(propertyGridObjs, EventArgs.Empty);
        }

        private void propertyGridObjs_Leave(object sender, EventArgs e)
        {
            InPropertyGrid = false;
        }

        /// <summary>
        /// Live-filters as the user types: on every keystroke, walks the currently selected
        /// object's property grid items (across every category) and selects the first row whose
        /// name contains the typed text (case-insensitive). This just jumps the grid's selection
        /// to that row — WinForms' PropertyGrid auto-scrolls the selected GridItem into view.
        /// </summary>
        private void propertySearchBar_SearchSubmitted(object sender, EventArgs e)
        {
            // Only searches when the user presses Enter or clicks the magnifying-glass button —
            // not on every keystroke — since live-search was jumping the selection around while
            // still typing.
            string query = propertySearchBar.SearchField.Text;
            if (string.IsNullOrEmpty(query)) return;

            GridItem match = FindPropertyGridItemFromRoot(query);

            if (match != null)
            {
                propertyGridObjs.SelectedGridItem = match;
            }

            propertyGridObjs.Focus();
        }

        /// <summary>
        /// Searches the whole grid from its top-level root (bypasses category grouping) for a
        /// GridItem whose label contains the query.
        /// </summary>
        private GridItem FindPropertyGridItemFromRoot(string query)
        {
            // Walking up from SelectedGridItem.Parent only works if something is already
            // selected in the grid. PropertyGrid usually auto-selects something once
            // SelectedObject is set, but that's not always guaranteed (freshly opened grid,
            // or environment-specific quirks under Wine/Winlator), so fall back to forcing a
            // selection first if nothing is selected yet.
            if (propertyGridObjs.SelectedGridItem == null && propertyGridObjs.SelectedObject != null)
            {
                propertyGridObjs.Refresh();
            }

            GridItem root = propertyGridObjs.SelectedGridItem;
            while (root != null && root.Parent != null)
            {
                root = root.Parent;
            }

            return FindPropertyGridItem(root, query);
        }

        private GridItem FindPropertyGridItem(GridItem node, string query)
        {
            if (node == null) return null;

            foreach (GridItem child in node.GridItems)
            {
                if (child.GridItemType == GridItemType.Property &&
                    child.PropertyDescriptor != null &&
                    child.Label != null &&
                    child.Label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return child;
                }

                GridItem found = FindPropertyGridItem(child, query);
                if (found != null) return found;
            }

            return null;
        }

        private void propertyGridObjs_PropertySortChanged(object sender, EventArgs e)
        {
            if (propertyGridObjs.PropertySort == PropertySort.CategorizedAlphabetical)
               {propertyGridObjs.PropertySort = PropertySort.Categorized;}
        }


        private void propertyGridObjs_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            InvalidateLinkedEntries();
            if (propertyGridObjs.SelectedObject is Re4QuadExtremeEditor.src.Class.SMX.SmxEditableEntry)
            {
                // SMX edit: update the room (culling / LightSwitch / colour / lighting) right away
                FileManager.ApplySmxToRoom();
            }
            glControl.Invalidate();
            propertyGridObjs.Refresh();
            treeViewObjs.Refresh();
        }

        private void propertyGridObjs_SelectedGridItemChanged(object sender, SelectedGridItemChangedEventArgs e)
        {
            //
            if (camera.isOrbitCamera())
            {
                camera.UpdateCameraOrbitOnChangeValue();
                camMtx = camera.GetViewMatrix();
            }
        }

        /// <summary>
        /// Wired to updateMethods.UpdateOrbitCamera, called from several *_Property "Line"
        /// setters (LIT Entry, ESAR/EAR/SAR, FSE, ESE, EMI, EFF EffectEntry, EFF EffectGroup)
        /// after a value change. This delegate was previously never assigned, so any of those
        /// setters running it threw a NullReferenceException as soon as a real edit reached
        /// that line - most visibly triggered by pasting a copied Line byte[] onto a different
        /// object. Mirrors the existing orbit-camera refresh pattern used elsewhere.
        /// </summary>
        private void UpdateOrbitCameraOnPropertyChange()
        {
            if (camera.isOrbitCamera())
            {
                camera.UpdateCameraOrbitOnChangeValue();
                camMtx = camera.GetViewMatrix();
            }
        }

        private void TreeViewUpdateSelecteds()
        {
            treeViewObjs.SelectedNodes = null;
            propertyGridObjs.SelectedObject = none;
        }

        private readonly Dictionary<Type, int> propertyScroll = new Dictionary<Type, int>();

        /// <summary>Another entry of the same kind keeps the properties scrolled to the same rows.</summary>
        private void ShowInPropertyGrid(object target)
        {
            propertyGridObjs.SelectedObject = target;
            int offset;
            if (ReferenceEquals(target, none) || !propertyScroll.TryGetValue(target.GetType(), out offset) || offset <= 0) return;
            Re4QuadExtremeEditor.src.Controls.PropertyGridScroll.Set(propertyGridObjs, offset);
            // the grid scrolls once more to its selected row after this message
            if (IsHandleCreated) BeginInvoke(new Action(() =>
            {
                if (ReferenceEquals(propertyGridObjs.SelectedObject, target)) Re4QuadExtremeEditor.src.Controls.PropertyGridScroll.Set(propertyGridObjs, offset);
            }));
        }

        private void treeViewObjs_AfterSelect(object sender, TreeViewEventArgs e)
        {
            propertiesTimer?.Stop(); // this shows them
            object shown = propertyGridObjs.SelectedObject;
            if (shown != null) propertyScroll[shown.GetType()] = Re4QuadExtremeEditor.src.Controls.PropertyGridScroll.Get(propertyGridObjs);
            SubSelection.Clear();
            TreeNode selected = ApplyCamTreeSelection(e.Node);
            if (e.Node is LinkedEntryRow link && link.LockPart)
                SubSelection.SetBadLock(link.Target);
            bool OldLastNodeIsNull = !(DataBase.LastSelectNode is Object3D);
            Re4QuadExtremeEditor.src.Class.Re4Lit.LitSceneBuilder.NoteSelectedNode(selected);   // remembers the last LIT light (SMX Options > Light this Object)
            //Console.WriteLine(e.Node);
            //Console.WriteLine(DataBase.SelectedNodes.Count);
            if (selected == null || selected.Parent == null || DataBase.SelectedNodes.Count == 0)
            {
                propertyGridObjs.SelectedObject = none;
                DataBase.LastSelectNode = null;
            }
            else if (DataBase.SelectedNodes.Count == 1 && selected is Object3D node)
            {
                DataBase.LastSelectNode = node;

                ShowInPropertyGrid(PropertyFactory.Create(node, updateMethods) ?? none);
            }
            else if (DataBase.SelectedNodes.Count > 1)
            {
                DataBase.LastSelectNode = DataBase.SelectedNodes.Last().Value;

                ShowInPropertyGrid(new MultiSelectProperty(DataBase.SelectedNodes.Values.ToList(), updateMethods));
            }
            else 
            {
                propertyGridObjs.SelectedObject = none;
                DataBase.LastSelectNode = null;
            }
            if (camera.isOrbitCamera())
            {
                if (OldLastNodeIsNull)
                {
                    camera.ResetOrbitToSelectedObject();
                }
                camera.UpdateCameraOrbitOnChangeObj();
                camMtx = camera.GetViewMatrix();
            }
            else if (Globals.AutoMoveToObjectOnTreeSelect && DataBase.SelectedNodes.Count == 1 && selected is Object3D autoMoveNode)
            {
                camera.JumpToLookAt(SubSelection.GetViewPosition(autoMoveNode));
                camMtx = camera.GetViewMatrix();
            }
            objectMove.UpdateSelection();
            glControl.Invalidate();
        }  

        #endregion


        #region Gerenciamento de arquivos //new

        private void toolStripMenuItemNewESL_Click(object sender, EventArgs e)
        {
            if (activeRoomBank != null && activeRoomBank.Number != 0)
            {
                if (DataBase.FileESL != null && !ConfirmCloseRoomBanks()) return;
                ushort room = ushort.Parse(Utils.ExtractRoomNumber(activeRoomBank.Room), System.Globalization.NumberStyles.HexNumber);
                FileManager.NewFileESL(room);
            }
            else FileManager.NewFileESL();
            Globals.FilePathESL = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNewETS_Classic_Click(object sender, EventArgs e)
        {
            FileManager.NewFileETS(Re4Version.Classic);
            Globals.FilePathETS = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNewETS_UHD_Click(object sender, EventArgs e)
        {
            FileManager.NewFileETS(Re4Version.UHD);
            Globals.FilePathETS = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNewITA_Classic_Click(object sender, EventArgs e)
        {
            FileManager.NewFileITA(Re4Version.Classic);
            Globals.FilePathITA = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNewITA_UHD_Click(object sender, EventArgs e)
        {
            FileManager.NewFileITA(Re4Version.UHD);
            Globals.FilePathITA = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNewAEV_Classic_Click(object sender, EventArgs e)
        {
            FileManager.NewFileAEV(Re4Version.Classic);
            Globals.FilePathAEV = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNewAEV_UHD_Click(object sender, EventArgs e)
        {
            FileManager.NewFileAEV(Re4Version.UHD);
            Globals.FilePathAEV = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNewAVL_Click(object sender, EventArgs e)
        {
            FileManager.NewFileAVL();
            // the game only reads V8 with the patch, and the names that unlock it are on by default
            DataBase.FileAVL.V8 = AvlV8.Enabled && MessageBox.Show(Lang.GetText(eLang.NewAvlV8Question), Lang.GetText(eLang.toolStripMenuItemNewAVL),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            Globals.FilePathAVL = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemNewSMX_Click(object sender, EventArgs e)
        {
            FileManager.NewFileSMX();
            Globals.FilePathSMX = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        #endregion

        #region Gerenciamento de arquivos //open

        private bool OpenIsUHD = false;
        private void toolStripMenuItemOpenESL_Click(object sender, EventArgs e)
        {
            SetInitialDirectory(openFileDialogESL, "ESL");
            openFileDialogESL.ShowDialog();
        }
        private void toolStripMenuItemOpenETS_Classic_Click(object sender, EventArgs e)
        {
            OpenIsUHD = false;
            SetInitialDirectory(openFileDialogETS, "ETS");
            openFileDialogETS.ShowDialog();
        }
        private void toolStripMenuItemOpenETS_UHD_Click(object sender, EventArgs e)
        {
            OpenIsUHD = true;
            SetInitialDirectory(openFileDialogETS, "ETS");
            openFileDialogETS.ShowDialog();
        }
        private void toolStripMenuItemOpenITA_Classic_Click(object sender, EventArgs e)
        {
            OpenIsUHD = false;
            SetInitialDirectory(openFileDialogITA, "ITA");
            openFileDialogITA.ShowDialog();
        }

        private void toolStripMenuItemOpenITA_UHD_Click(object sender, EventArgs e)
        {
            OpenIsUHD = true;
            SetInitialDirectory(openFileDialogITA, "ITA");
            openFileDialogITA.ShowDialog();
        }

        private void toolStripMenuItemOpenAEV_Classic_Click(object sender, EventArgs e)
        {
            OpenIsUHD = false;
            SetInitialDirectory(openFileDialogAEV, "AEV");
            openFileDialogAEV.ShowDialog();
        }

        private void toolStripMenuItemOpenAEV_UHD_Click(object sender, EventArgs e)
        {
            OpenIsUHD = true;
            SetInitialDirectory(openFileDialogAEV, "AEV");
            openFileDialogAEV.ShowDialog();
        }

        // The file is opened while the dialog is still open: e.Cancel keeps it there when the file is not usable
        private void OpenFromDialog(OpenFileDialog dialog, CancelEventArgs e, string type, Action<FileStream, FileInfo> load = null)
        {
            // some systems tell it twice, the second time without a name
            if (!string.IsNullOrEmpty(dialog.FileName)) e.Cancel = !OpenFile(dialog.FileName, type, load);
        }

        private void openFileDialogESL_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogESL, e, "ESL"); }
        private void openFileDialogETS_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogETS, e, "ETS", OpenIsUHD ? (Action<FileStream, FileInfo>)FileManager.LoadFileETS_UHD : FileManager.LoadFileETS_Classic); }
        private void openFileDialogITA_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogITA, e, "ITA", OpenIsUHD ? (Action<FileStream, FileInfo>)FileManager.LoadFileITA_UHD : FileManager.LoadFileITA_Classic); }
        private void openFileDialogAEV_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogAEV, e, "AEV", OpenIsUHD ? (Action<FileStream, FileInfo>)FileManager.LoadFileAEV_UHD : FileManager.LoadFileAEV_Classic); }
        #endregion

        #region Gerenciamento de arquivos //Clear

        private void toolStripMenuItemClear_DropDownOpening(object sender, EventArgs e)
        {
            toolStripMenuItemClearESL.Enabled = DataBase.FileESL != null;
            toolStripMenuItemClearETS.Enabled = DataBase.FileETS != null;
            toolStripMenuItemClearITA.Enabled = DataBase.FileITA != null;
            toolStripMenuItemClearAEV.Enabled = DataBase.FileAEV != null;
            toolStripMenuItemClearDSE.Enabled = DataBase.FileDSE != null;
            toolStripMenuItemClearFSE.Enabled = DataBase.FileFSE != null;
            toolStripMenuItemClearSAR.Enabled = DataBase.FileSAR != null;
            toolStripMenuItemClearEAR.Enabled = DataBase.FileEAR != null;
            toolStripMenuItemClearEMI.Enabled = DataBase.FileEMI != null;
            toolStripMenuItemClearAVL.Enabled = DataBase.FileAVL != null;
            toolStripMenuItemClearSMX.Enabled = DataBase.FileSMX != null;
            toolStripMenuItemClearCAM.Enabled = DataBase.FileCAM != null;
            toolStripMenuItemClearRTP.Enabled = DataBase.FileRTP != null;
            toolStripMenuItemClearESE.Enabled = DataBase.FileESE != null;
            toolStripMenuItemClearLIT.Enabled = DataBase.FileLIT != null;
            toolStripMenuItemClearEFFBLOB.Enabled = DataBase.FileEFF != null;
            SetMenuEnabled(toolStripMenuItemClearSHD, DataBase.FileSHD != null);
            SetMenuEnabled(toolStripMenuItemClearSAT, DataBase.FileSAT != null);
            SetMenuEnabled(toolStripMenuItemClearEAT, DataBase.FileEAT != null);
            SetMenuEnabled(toolStripMenuItemClearBLK, DataBase.FileBLK != null);
            SetMenuEnabled(toolStripMenuItemClearOSD, DataBase.FileOSD != null);
            SetMenuEnabled(toolStripMenuItemClearMDT, DataBase.FileMDT != null);
            SetMenuEnabled(toolStripMenuItemClearANM, DataBase.FileANM != null);
            SetMenuEnabled(toolStripMenuItemClearSLD, DataBase.FileSLD != null);
            SetMenuEnabled(toolStripMenuItemClearSMD, DataBase.FileSMD != null);
        }

        /// <summary>Enables/disables a menu item that is created in code (it can be null, e.g. the hidden SLD ones).</summary>
        private static void SetMenuEnabled(ToolStripMenuItem item, bool enabled)
        {
            if (item != null) item.Enabled = enabled;
        }

        // ---- Undo for "Clear" -------------------------------------------------------------
        // Every Clear first stores a snapshot of all loaded files (same serializer as the
        // .re4qrp project, files only: no room/camera), so Ctrl+Z after an accidental Clear
        // brings the files back and Ctrl+Shift+Z clears them again.
        private bool clearUndoSuppressed = false;

        private void PushClearUndoSnapshot()
        {
            if (clearUndoSuppressed) return;
            string path = CreateFilesSnapshot();
            if (path != null) UndoManager.PushFilesSnapshot(path);
        }

        private void AfterUndoStateRestore(ICollection<GroupType> groups, bool nodesChanged)
        {
            if (groups.Contains(GroupType.SAT)) DataBase.FileSAT?.Touch();
            if (groups.Contains(GroupType.EAT)) DataBase.FileEAT?.Touch();
            if (groups.Contains(GroupType.SMX)) FileManager.ApplySmxToRoom();
        }

        private string CreateFilesSnapshot()
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "re4q_undo_" + Guid.NewGuid().ToString("N") + ".re4qrp");
                ProjectManager.SaveProject(path, null, true);
                return path;
            }
            catch (Exception ex) { Program.LogError(ex, "Create Clear All undo snapshot"); return null; }
        }

        private void RestoreFilesSnapshot(string path)
        {
            // replace the current files by the snapshot: clear everything first so a file that
            // is loaded now but wasn't in the snapshot disappears too
            bool old = clearUndoSuppressed;
            clearUndoSuppressed = true;
            try
            {
                ClearAllFilesCore(this, EventArgs.Empty);
                ProjectManager.LoadProject(path, null, true);
                ShowMaps();
            }
            finally { clearUndoSuppressed = old; }
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemClearAll_Click(object sender, EventArgs e)
        {
            CrashLog.Write("Clear All requested. EFF=" + Globals.FilePathEFFBLOB + " SMD=" + Globals.FilePathSMD);
            PushClearUndoSnapshot();
            bool prevSuppressed = clearUndoSuppressed;
            clearUndoSuppressed = true;
            try { ClearAllFilesCore(sender, e); }
            finally { clearUndoSuppressed = prevSuppressed; }
            ClearLeonSpawn(); // not in ClearAllFilesCore: undoing a Clear must not close it, the snapshot does not hold it
        }

        private bool clearingScene;

        private void ClearAllFilesCore(object sender, EventArgs e)
        {
            if (clearingScene) return;
            clearingScene = true;
            treeViewObjs.BeginUpdate();
            CrashLog.Write("Clear files begin");
            try
            {
                if (glResourcesLoaded) glControl.MakeCurrent();
                EndGizmoDrag();
                LeaveCamView();
                if (MoveObj.MoveWithCameraActive) MoveObj.EndMoveWithCamera();
                TreeViewUpdateSelecteds();
                SubSelection.Clear();
                ResetRoomBanks();
                if (DataBase.FileESL != null) { CrashLog.Write("Clear ESL"); toolStripMenuItemClearESL_Click(sender, e); }
                if (DataBase.FileETS != null) { CrashLog.Write("Clear ETS"); toolStripMenuItemClearETS_Click(sender, e); }
                if (DataBase.FileITA != null) { CrashLog.Write("Clear ITA"); toolStripMenuItemClearITA_Click(sender, e); }
                if (DataBase.FileAEV != null) { CrashLog.Write("Clear AEV"); toolStripMenuItemClearAEV_Click(sender, e); }
                if (DataBase.FileDSE != null) { CrashLog.Write("Clear DSE"); toolStripMenuItemClearDSE_Click(sender, e); }
                if (DataBase.FileFSE != null) { CrashLog.Write("Clear FSE"); toolStripMenuItemClearFSE_Click(sender, e); }
                if (DataBase.FileSAR != null) { CrashLog.Write("Clear SAR"); toolStripMenuItemClearSAR_Click(sender, e); }
                if (DataBase.FileEAR != null) { CrashLog.Write("Clear EAR"); toolStripMenuItemClearEAR_Click(sender, e); }
                if (DataBase.FileEMI != null) { CrashLog.Write("Clear EMI"); toolStripMenuItemClearEMI_Click(sender, e); }
                if (DataBase.FileAVL != null) { CrashLog.Write("Clear AVL"); toolStripMenuItemClearAVL_Click(sender, e); }
                if (DataBase.FileSMX != null) { CrashLog.Write("Clear SMX"); toolStripMenuItemClearSMX_Click(sender, e); }
                if (DataBase.FileCAM != null) { CrashLog.Write("Clear CAM"); toolStripMenuItemClearCAM_Click(sender, e); }
                if (DataBase.FileRTP != null) { CrashLog.Write("Clear RTP"); toolStripMenuItemClearRTP_Click(sender, e); }
                if (DataBase.FileESE != null) { CrashLog.Write("Clear ESE"); toolStripMenuItemClearESE_Click(sender, e); }
                if (DataBase.FileLIT != null) { CrashLog.Write("Clear LIT"); toolStripMenuItemClearLIT_Click(sender, e); }
                if (DataBase.FileEFF != null) { CrashLog.Write("Clear EFF"); toolStripMenuItemClearEFFBLOB_Click(sender, e); }
                if (DataBase.FileSHD != null) { CrashLog.Write("Clear SHD"); FileManager.ClearSHD(); }
                if (DataBase.FileSAT != null) { CrashLog.Write("Clear SAT"); FileManager.ClearSAT(); }
                if (DataBase.FileEAT != null) { CrashLog.Write("Clear EAT"); FileManager.ClearEAT(); }
                if (DataBase.FileSLD != null) { CrashLog.Write("Clear SLD"); FileManager.ClearSLD(); }
                if (DataBase.FileSMD != null) { CrashLog.Write("Clear SMD"); FileManager.ClearSMD(); }
                if (DataBase.FileOSD != null) { CrashLog.Write("Clear OSD"); FileManager.ClearOSD(); }
                if (DataBase.FileANM != null) { CrashLog.Write("Clear ANM"); FileManager.ClearANM(); }
                if (DataBase.FileMDT != null) { CrashLog.Write("Clear MDT"); FileManager.ClearMDT(); }
                if (DataBase.FileBLK != null) { CrashLog.Write("Clear BLK"); FileManager.ClearBLK(); }
                Globals.FilePathSHD = Globals.FilePathSAT = Globals.FilePathEAT = Globals.FilePathSLD = null;
                Globals.FilePathSMD = Globals.FilePathOSD = Globals.FilePathBLK = Globals.FilePathANM = Globals.FilePathMDT = null;
                CrashLog.Write("Clear files complete");
            }
            catch (Exception ex)
            {
                Program.LogError(ex, "Clear files");
                throw;
            }
            finally
            {
                clearingScene = false;
                treeViewObjs.EndUpdate();
                glControl.Invalidate();
            }
        }

        private void toolStripMenuItemClearESL_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearESL();
            Globals.FilePathESL = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemClearETS_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearETS();
            Globals.FilePathETS = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemClearITA_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearITA();
            Globals.FilePathITA = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemClearAEV_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearAEV();
            Globals.FilePathAEV = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void toolStripMenuItemClearDSE_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearDSE();
            Globals.FilePathDSE = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearFSE_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearFSE();
            Globals.FilePathFSE = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearSAR_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearSAR();
            Globals.FilePathSAR = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearEAR_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearEAR();
            Globals.FilePathEAR = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearEMI_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearEMI();
            Globals.FilePathEMI = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearAVL_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearAVL();
            Globals.FilePathAVL = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearSMX_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearSMX();
            Globals.FilePathSMX = null;
            TreeViewUpdateSelecteds();
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearCAM_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearCAM();
            Globals.FilePathCAM = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearRTP_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearRTP();
            Globals.FilePathRTP = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearESE_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearESE();
            Globals.FilePathESE = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearLIT_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearLIT();
            Globals.FilePathLIT = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }
        private void toolStripMenuItemClearEFFBLOB_Click(object sender, EventArgs e)
        {
            PushClearUndoSnapshot();
            FileManager.ClearEFF();
            Globals.FilePathEFFBLOB = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }



        #endregion

        #region Gerenciamento de arquivos //Save As..

        private void toolStripMenuItemSaveAs_DropDownOpening(object sender, EventArgs e)
        {
            toolStripMenuItemSaveAsESL.Enabled = DataBase.FileESL != null;
            toolStripMenuItemSaveAsETS.Enabled = DataBase.FileETS != null;
            toolStripMenuItemSaveAsITA.Enabled = DataBase.FileITA != null;
            toolStripMenuItemSaveAsAEV.Enabled = DataBase.FileAEV != null;
            toolStripMenuItemSaveAsDSE.Enabled = DataBase.FileDSE != null;
            toolStripMenuItemSaveAsFSE.Enabled = DataBase.FileFSE != null;
            toolStripMenuItemSaveAsSAR.Enabled = DataBase.FileSAR != null;
            toolStripMenuItemSaveAsEAR.Enabled = DataBase.FileEAR != null;
            toolStripMenuItemSaveAsEMI.Enabled = DataBase.FileEMI != null;
            toolStripMenuItemSaveAsESE.Enabled = DataBase.FileESE != null;
            toolStripMenuItemSaveAsLIT.Enabled = DataBase.FileLIT != null;
            toolStripMenuItemSaveAsEFFBLOB.Enabled = DataBase.FileEFF != null;
            SetMenuEnabled(toolStripMenuItemSaveAsAVL, DataBase.FileAVL != null);
            SetMenuEnabled(toolStripMenuItemSaveAsSMX, DataBase.FileSMX != null);
            SetMenuEnabled(toolStripMenuItemSaveAsCAM, DataBase.FileCAM != null);
            SetMenuEnabled(toolStripMenuItemSaveAsRTP, DataBase.FileRTP != null);
            SetMenuEnabled(toolStripMenuItemSaveAsSHD, DataBase.FileSHD != null);
            SetMenuEnabled(toolStripMenuItemSaveAsSAT, DataBase.FileSAT != null);
            SetMenuEnabled(toolStripMenuItemSaveAsEAT, DataBase.FileEAT != null);
            SetMenuEnabled(toolStripMenuItemSaveAsBLK, DataBase.FileBLK != null);
            SetMenuEnabled(toolStripMenuItemSaveAsOSD, DataBase.FileOSD != null);
            SetMenuEnabled(toolStripMenuItemSaveAsMDT, DataBase.FileMDT != null);
            SetMenuEnabled(toolStripMenuItemSaveAsANM, DataBase.FileANM != null);
            SetMenuEnabled(toolStripMenuItemSaveAsSLD, DataBase.FileSLD != null);
            SetMenuEnabled(toolStripMenuItemSaveAsSMD, DataBase.FileSMD != null);

            if (DataBase.FileETS != null && DataBase.FileETS.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveAsETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsETS_Classic);
            }
            else if (DataBase.FileETS != null && DataBase.FileETS.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveAsETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsETS_UHD);
            }
            else 
            {
                toolStripMenuItemSaveAsETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsETS);
            }

            if (DataBase.FileITA != null && DataBase.FileITA.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveAsITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsITA_Classic);
            }
            else if (DataBase.FileITA != null && DataBase.FileITA.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveAsITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsITA_UHD);
            }
            else
            {
                toolStripMenuItemSaveAsITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsITA);
            }

            if (DataBase.FileAEV != null && DataBase.FileAEV.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveAsAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsAEV_Classic);
            }
            else if (DataBase.FileAEV != null && DataBase.FileAEV.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveAsAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsAEV_UHD);
            }
            else
            {
                toolStripMenuItemSaveAsAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsAEV);
            }
        }

        private void toolStripMenuItemSaveAsESL_Click(object sender, EventArgs e) { PrepareSaveEsl(); ShowSaveAs(saveFileDialogESL, Globals.FilePathESL, "ESL"); }

        private void toolStripMenuItemSaveAsETS_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogETS, Globals.FilePathETS, "ETS"); }

        private void toolStripMenuItemSaveAsITA_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogITA, Globals.FilePathITA, "ITA"); }

        private void toolStripMenuItemSaveAsAEV_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogAEV, Globals.FilePathAEV, "AEV"); }

        private void saveFileDialogESL_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogESL, e, FileManager.SaveFileESL, p => Globals.FilePathESL = p); }

        private void saveFileDialogETS_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogETS, e, FileManager.SaveFileETS, p => Globals.FilePathETS = p); }

        private void saveFileDialogITA_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogITA, e, FileManager.SaveFileITA, p => Globals.FilePathITA = p); }

        private void saveFileDialogAEV_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogAEV, e, FileManager.SaveFileAEV, p => Globals.FilePathAEV = p); }

        #endregion

        #region Gerenciamento de arquivos //Save

        private static void SetSaveAvailable(ToolStripMenuItem item, bool canSave)
        {
            if (item is Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem saveItem)
            {
                saveItem.Enabled = true;
                saveItem.CanSave = canSave;
                saveItem.RefreshCheckbox();
                saveItem.ForeColor = canSave ? PresetUi.Text : SystemColors.GrayText;
            }
            else SetMenuEnabled(item, canSave);
        }

        private static bool IncludesSave(ToolStripMenuItem item, bool respectSelection)
        {
            return !respectSelection || !(item is Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem saveItem) || saveItem.IncludedInSaveAll;
        }

        private void toolStripMenuItemSave_DropDownOpening(object sender, EventArgs e)
        {
            if (toolStripMenuItemSave.DropDown is ToolStripDropDownMenu menu)
            {
                menu.ShowImageMargin = !Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem.Choosing;
                menu.ShowCheckMargin = Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem.Choosing;
            }
            SetSaveAvailable(toolStripMenuItemSaveESL, DataBase.FileESL != null);
            SetSaveAvailable(toolStripMenuItemSaveETS, DataBase.FileETS != null);
            SetSaveAvailable(toolStripMenuItemSaveITA, DataBase.FileITA != null);
            SetSaveAvailable(toolStripMenuItemSaveAEV, DataBase.FileAEV != null);
            SetSaveAvailable(toolStripMenuItemSaveDSE, DataBase.FileDSE != null);
            SetSaveAvailable(toolStripMenuItemSaveFSE, DataBase.FileFSE != null);
            SetSaveAvailable(toolStripMenuItemSaveSAR, DataBase.FileSAR != null);
            SetSaveAvailable(toolStripMenuItemSaveEAR, DataBase.FileEAR != null);
            SetSaveAvailable(toolStripMenuItemSaveEMI, DataBase.FileEMI != null);
            SetSaveAvailable(toolStripMenuItemSaveAVL, DataBase.FileAVL != null);
            SetSaveAvailable(toolStripMenuItemSaveSMX, DataBase.FileSMX != null);
            SetSaveAvailable(toolStripMenuItemSaveCAM, DataBase.FileCAM != null);
            SetSaveAvailable(toolStripMenuItemSaveRTP, DataBase.FileRTP != null);
            SetSaveAvailable(toolStripMenuItemSaveESE, DataBase.FileESE != null);
            SetSaveAvailable(toolStripMenuItemSaveLIT, DataBase.FileLIT != null);
            SetSaveAvailable(toolStripMenuItemSaveEFFBLOB, DataBase.FileEFF != null);
            SetSaveAvailable(toolStripMenuItemSaveSHD, DataBase.FileSHD != null);
            SetSaveAvailable(toolStripMenuItemSaveSAT, DataBase.FileSAT != null);
            SetSaveAvailable(toolStripMenuItemSaveEAT, DataBase.FileEAT != null);
            SetSaveAvailable(toolStripMenuItemSaveBLK, DataBase.FileBLK != null);
            SetSaveAvailable(toolStripMenuItemSaveOSD, DataBase.FileOSD != null);
            SetSaveAvailable(toolStripMenuItemSaveMDT, DataBase.FileMDT != null);
            SetSaveAvailable(toolStripMenuItemSaveANM, DataBase.FileANM != null);
            SetSaveAvailable(toolStripMenuItemSaveSLD, DataBase.FileSLD != null);
            SetSaveAvailable(toolStripMenuItemSaveSMD, DataBase.FileSMD != null);

            SetSaveAvailable(toolStripMenuItemSaveMapTextures, MapTextures.Pack?.Changed == true);

            if (DataBase.FileETS != null && DataBase.FileETS.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveETS_Classic);
            }
            else if (DataBase.FileETS != null && DataBase.FileETS.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveETS_UHD);
            }
            else
            {
                toolStripMenuItemSaveETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveETS);
            }

            if (DataBase.FileITA != null && DataBase.FileITA.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveITA_Classic);
            }
            else if (DataBase.FileITA != null && DataBase.FileITA.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveITA_UHD);
            }
            else
            {
                toolStripMenuItemSaveITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveITA);
            }

            if (DataBase.FileAEV != null && DataBase.FileAEV.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveAEV_Classic);
            }
            else if (DataBase.FileAEV != null && DataBase.FileAEV.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveAEV_UHD);
            }
            else
            {
                toolStripMenuItemSaveAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveAEV);
            }

        }

        private void toolStripMenuItemSaveAll_Click(object sender, EventArgs e)
        {
            SaveAllFiles(true);
        }

        /// <param name="otherMaps">Also the maps that are not on the screen.</param>
        private void SaveAllFiles(bool respectSelection, bool otherMaps = false)
        {
            object sender = this;
            var e = EventArgs.Empty;
            bool one = savingMaps; // called again for each of the other maps
            unsavedFiles = 0;
            if (!one) savedRoomFileTypes.Clear();
            if (DataBase.FileESL != null && IncludesSave(toolStripMenuItemSaveESL, respectSelection)) toolStripMenuItemSaveESL_Click(sender, e);
            if (DataBase.FileETS != null && IncludesSave(toolStripMenuItemSaveETS, respectSelection)) toolStripMenuItemSaveETS_Click(sender, e);
            if (DataBase.FileITA != null && IncludesSave(toolStripMenuItemSaveITA, respectSelection)) toolStripMenuItemSaveITA_Click(sender, e);
            if (DataBase.FileAEV != null && IncludesSave(toolStripMenuItemSaveAEV, respectSelection)) toolStripMenuItemSaveAEV_Click(sender, e);
            if (DataBase.FileDSE != null && IncludesSave(toolStripMenuItemSaveDSE, respectSelection)) toolStripMenuItemSaveDSE_Click(sender, e);
            if (DataBase.FileFSE != null && IncludesSave(toolStripMenuItemSaveFSE, respectSelection)) toolStripMenuItemSaveFSE_Click(sender, e);
            if (DataBase.FileSAR != null && IncludesSave(toolStripMenuItemSaveSAR, respectSelection)) toolStripMenuItemSaveSAR_Click(sender, e);
            if (DataBase.FileEAR != null && IncludesSave(toolStripMenuItemSaveEAR, respectSelection)) toolStripMenuItemSaveEAR_Click(sender, e);
            if (DataBase.FileEMI != null && IncludesSave(toolStripMenuItemSaveEMI, respectSelection)) toolStripMenuItemSaveEMI_Click(sender, e);
            if (DataBase.FileAVL != null && IncludesSave(toolStripMenuItemSaveAVL, respectSelection)) toolStripMenuItemSaveAVL_Click(sender, e);
            if (DataBase.FileSMX != null && IncludesSave(toolStripMenuItemSaveSMX, respectSelection)) toolStripMenuItemSaveSMX_Click(sender, e);
            if (DataBase.FileCAM != null && IncludesSave(toolStripMenuItemSaveCAM, respectSelection)) toolStripMenuItemSaveCAM_Click(sender, e);
            if (DataBase.FileRTP != null && IncludesSave(toolStripMenuItemSaveRTP, respectSelection)) toolStripMenuItemSaveRTP_Click(sender, e);
            if (DataBase.FileESE != null && IncludesSave(toolStripMenuItemSaveESE, respectSelection)) toolStripMenuItemSaveESE_Click(sender, e);
            if (DataBase.FileLIT != null && IncludesSave(toolStripMenuItemSaveLIT, respectSelection)) toolStripMenuItemSaveLIT_Click(sender, e);
            if (DataBase.FileEFF != null && IncludesSave(toolStripMenuItemSaveEFFBLOB, respectSelection)) toolStripMenuItemSaveEFFBLOB_Click(sender, e);
            if (IncludesSave(toolStripMenuItemSaveSHD, respectSelection) && DataBase.FileSHD != null) SaveNewAgeFile(Globals.FilePathSHD, FileManager.SaveFileSHD, saveFileDialogSHD, "SHD");
            if (IncludesSave(toolStripMenuItemSaveBLK, respectSelection) && DataBase.FileBLK != null) SaveNewAgeFile(Globals.FilePathBLK, FileManager.SaveFileBLK, saveFileDialogBLK, "BLK");
            if (IncludesSave(toolStripMenuItemSaveSAT, respectSelection) && DataBase.FileSAT != null) SaveNewAgeFile(Globals.FilePathSAT, FileManager.SaveFileSAT, saveFileDialogSAT, "SAT");
            if (IncludesSave(toolStripMenuItemSaveEAT, respectSelection) && DataBase.FileEAT != null) SaveNewAgeFile(Globals.FilePathEAT, FileManager.SaveFileEAT, saveFileDialogEAT, "EAT");
            if (IncludesSave(toolStripMenuItemSaveOSD, respectSelection) && DataBase.FileOSD != null) SaveNewAgeFile(Globals.FilePathOSD, FileManager.SaveFileOSD, saveFileDialogOSD, "OSD");
            if (IncludesSave(toolStripMenuItemSaveSLD, respectSelection) && DataBase.FileSLD != null && saveFileDialogSLD != null) SaveNewAgeFile(Globals.FilePathSLD, FileManager.SaveFileSLD, saveFileDialogSLD, "SLD");
            if (IncludesSave(toolStripMenuItemSaveANM, respectSelection) && DataBase.FileANM != null && saveFileDialogANM != null) SaveNewAgeFile(Globals.FilePathANM, SaveAnm, saveFileDialogANM, "ANM");
            if (IncludesSave(toolStripMenuItemSaveMDT, respectSelection) && MdtNeedsSave()) SaveNewAgeFile(Globals.FilePathMDT, FileManager.SaveFileMDT, saveFileDialogMDT, "MDT");
            if (IncludesSave(toolStripMenuItemSaveSMD, respectSelection)) SaveAllSmd();
            if (IncludesSave(toolStripMenuItemSaveMapTextures, respectSelection)) SaveMapFiles(false);
            SaveInactiveBanks(respectSelection);
            if (one) return;
            if (otherMaps) SaveOtherMaps(respectSelection);
            ShowSaveAllStatus(respectSelection);
            string summary = savedRoomFileTypes.Count == 0 ? Lang.T("No room files saved") :
                Lang.T("Saved {0}", string.Join(", ", savedRoomFileTypes.OrderBy(type => type)));
            if (unsavedFiles > 0) summary += "  " + Lang.T("{0} files could not be saved", unsavedFiles);
            ShowEditStatus(summary);
        }

        /// <summary>
        /// Green message in the menu bar (between "Select Room" and the FPS label) after Save All, from the menu, Ctrl+S or the exit dialog.
        /// It keeps the time of the last Save All, so it is always clear whether and when the files were saved.
        /// </summary>
        private void ShowSaveAllStatus(bool respectSelection)
        {
            // every loaded file is either in the count or named as left out
            Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem.Refresh?.Invoke();
            var left = !respectSelection ? new List<string>() : toolStripMenuItemSave.DropDownItems.OfType<Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem>()
                .Where(i => i.CanSave && !i.IncludedInSaveAll).Select(i => i.Name.Replace("toolStripMenuItemSave", "").Replace("EFFBLOB", "EFF")).ToList();
            toolStripLabelSaveStatus.ToolTipText = string.Join(", ", savedRoomFileTypes.OrderBy(type => type));
            // ponytail: fixed English text - upgrade path: add an eLang entry (and its translations) if it must follow the interface language
            if (unsavedFiles > 0)
            {
                toolStripLabelSaveStatus.Text = string.Format(Lang.GetText(eLang.SaveAllIncomplete), unsavedFiles);
                toolStripLabelSaveStatus.ForeColor = Globals.DarkMode ? Color.FromArgb(255, 110, 90) : Color.FromArgb(190, 20, 0);
            }
            else
            {
                toolStripLabelSaveStatus.Text = "\u2714 " + (left.Count == 0 ? Lang.T("Saved All") : Lang.T("Saved, without {0}", string.Join(", ", left))) + " (" + savedRoomFileTypes.Count + ")  " + DateTime.Now.ToString("HH:mm:ss");
                toolStripLabelSaveStatus.ForeColor = Globals.DarkMode ? Color.FromArgb(80, 220, 80) : Color.FromArgb(0, 130, 0);
            }
            toolStripLabelSaveStatus.Visible = true;
            menuStripMenu.Invalidate();
        }

        /// <summary>
        /// Salva o projeto ativo diretamente no caminho já conhecido (Globals.LastProjectPath),
        /// sem abrir nenhum dialog. Usado pelo fluxo de confirmação de saída.
        /// Retorna true se conseguiu salvar.
        /// </summary>
        private bool SaveActiveProjectDirectly()
        {
            if (string.IsNullOrEmpty(Globals.LastProjectPath) || !Globals.IsProjectActive)
            {
                return false;
            }

            try
            {
                ProjectManager.SaveProject(Globals.LastProjectPath, camera);
                SaveLastProjectPath(Globals.LastProjectPath);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Lang.GetText(eLang.MessageBoxErrorTitle), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void toolStripMenuItemSaveProject_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "RE4 Quad Remake Project|*" + ProjectManager.ProjectExtension;
                dlg.DefaultExt = ProjectManager.ProjectExtension;
                dlg.Title = Lang.T("Save Re4 Quad Project");
                if (!string.IsNullOrEmpty(Globals.LastProjectPath))
                {
                    dlg.InitialDirectory = System.IO.Path.GetDirectoryName(Globals.LastProjectPath);
                }
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        ProjectManager.SaveProject(dlg.FileName, camera);
                        SaveLastProjectPath(dlg.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, Lang.GetText(eLang.MessageBoxErrorTitle), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void toolStripMenuItemOpenProject_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "RE4 Quad Remake Project|*" + ProjectManager.ProjectExtension;
                dlg.DefaultExt = ProjectManager.ProjectExtension;
                dlg.Title = Lang.T("Open Re4 Quad Project");
                if (!string.IsNullOrEmpty(Globals.LastProjectPath))
                {
                    dlg.InitialDirectory = System.IO.Path.GetDirectoryName(Globals.LastProjectPath);
                }
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    OpenProjectFile(dlg.FileName);
                }
            }
        }

        private void SaveLastProjectPath(string path)
        {
            Globals.LastProjectPath = path;
            Globals.IsProjectActive = true;
            if (Globals.BackupConfigs != null)
            {
                Globals.BackupConfigs.LastProjectPath = path;
                try { Re4QuadExtremeEditor.src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs); } catch { }
            }
        }

        public void OpenProjectFileWhenReady(string path)
        {
            explicitStartupProject = true;
            if (glResourcesLoaded)
            {
                OpenProjectFile(path);
            }
            else
            {
                pendingProjectPathToOpen = path;
            }
        }

        public void OpenProjectFile(string path)
        {
            if (!ConfirmCloseRoomBanks()) return;
            try
            {
                ResetRoomBanks();
                ProjectManager.LoadProject(path, camera);

                // the SMD is only visible in Edit Map Mode
                if (DataBase.FileSMD != null && !Globals.EditMapMode && Globals.EditMapModeAvailable)
                {
                    Globals.EditMapMode = true;
                    Globals.BackupConfigs.EditMapMode = true;
                    ApplyEditMapModeUI();
                }
                ShowMaps();

                if (DataBase.SelectedRoom != null)
                {
                    SelectRoom_onLoadButtonClick(DataBase.SelectedRoom.GetRoomInfo, EventArgs.Empty);
                }
                else
                {
                    SelectRoom_onLoadButtonClick(string.Empty, EventArgs.Empty);
                }

                TreeViewUpdateSelecteds();
                glControl.Invalidate();

                SaveLastProjectPath(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Lang.GetText(eLang.MessageBoxErrorTitle), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void toolStripMenuItemSaveESL_Click(object sender, EventArgs e) { PrepareSaveEsl(); SaveNewAgeFile(Globals.FilePathESL, FileManager.SaveFileESL, saveFileDialogESL, "ESL"); }

        private void toolStripMenuItemSaveETS_Click(object sender, EventArgs e) { SaveNewAgeFile(Globals.FilePathETS, FileManager.SaveFileETS, saveFileDialogETS, "ETS"); }

        private void toolStripMenuItemSaveITA_Click(object sender, EventArgs e) { SaveNewAgeFile(Globals.FilePathITA, FileManager.SaveFileITA, saveFileDialogITA, "ITA"); }

        private void toolStripMenuItemSaveAEV_Click(object sender, EventArgs e) { SaveNewAgeFile(Globals.FilePathAEV, FileManager.SaveFileAEV, saveFileDialogAEV, "AEV"); }


        // ===== NewAge Open Handlers =====
        private void toolStripMenuItemOpenDSE_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogDSE, "DSE"); openFileDialogDSE.ShowDialog(); }
        private void toolStripMenuItemOpenFSE_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogFSE, "FSE"); openFileDialogFSE.ShowDialog(); }
        private void toolStripMenuItemOpenSAR_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogSAR, "SAR"); openFileDialogSAR.ShowDialog(); }
        private void toolStripMenuItemOpenEAR_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogEAR, "EAR"); openFileDialogEAR.ShowDialog(); }
        private void toolStripMenuItemOpenEMI_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogEMI, "EMI"); openFileDialogEMI.ShowDialog(); }
        private void toolStripMenuItemOpenAVL_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogAVL, "AVL"); openFileDialogAVL.ShowDialog(); }
        private void toolStripMenuItemOpenSMX_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogSMX, "SMX"); openFileDialogSMX.ShowDialog(); }
        private void toolStripMenuItemOpenCAM_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogCAM, "CAM"); openFileDialogCAM.ShowDialog(); }
        private void toolStripMenuItemOpenRTP_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogRTP, "RTP"); openFileDialogRTP.ShowDialog(); }
        private void toolStripMenuItemOpenESE_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogESE, "ESE"); openFileDialogESE.ShowDialog(); }
        private void toolStripMenuItemOpenLIT_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogLIT, "LIT"); openFileDialogLIT.ShowDialog(); }
        private void toolStripMenuItemOpenEFFBLOB_Click(object sender, EventArgs e) { SetInitialDirectory(openFileDialogEFFBLOB, "EFF"); openFileDialogEFFBLOB.ShowDialog(); }

        private void openFileDialogDSE_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogDSE, e, "DSE"); }
        private void openFileDialogFSE_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogFSE, e, "FSE"); }
        private void openFileDialogSAR_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogSAR, e, "SAR"); }
        private void openFileDialogEAR_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogEAR, e, "EAR"); }
        private void openFileDialogEMI_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogEMI, e, "EMI"); }
        private void openFileDialogAVL_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogAVL, e, "AVL"); }
        private void openFileDialogSMX_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogSMX, e, "SMX"); }
        private void openFileDialogCAM_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogCAM, e, "CAM"); }
        private void openFileDialogRTP_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogRTP, e, "RTP"); }
        private void openFileDialogESE_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogESE, e, "ESE"); }
        private void openFileDialogLIT_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogLIT, e, "LIT"); }
        private void openFileDialogEFFBLOB_FileOk(object sender, CancelEventArgs e) { OpenFromDialog(openFileDialogEFFBLOB, e, "EFF"); }

        // ===== NewAge Save Handlers =====
        // Files the last Save / Save All could not write (error, or the Save As window was cancelled)
        private int unsavedFiles;

        /// <summary>Writes one file (see SafeFileWriter); shows the error and returns false when it could not be saved.</summary>
        private bool TrySaveFile(string path, Action<FileStream> save)
        {
            try
            {
                Re4LfsConverter.Write(path, save);
                NoteFileSaved(path, save);
                return true;
            }
            catch (Exception ex)
            {
                Program.LogError(ex, "Save " + path);
                MessageBox.Show(string.Format(Lang.GetText(eLang.SaveFailed), path) + "\n\n" + ex.Message, Lang.GetText(eLang.MessageBoxErrorTitle), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>The type of the open file is the first choice: "name.esl" or the packed "name.esl.lfs".</summary>
        private void PrepareSaveEsl()
        {
            bool packed = Re4LfsConverter.IsLfs(Globals.FilePathESL);
            saveFileDialogESL.DefaultExt = packed ? "lfs" : "esl";
            saveFileDialogESL.Filter = "ESL File|*.ESL|ESL File (LFS)|*.ESL.LFS";
            saveFileDialogESL.FilterIndex = packed ? 2 : 1;
        }

        /// <summary>FileOk of every save dialog: the dialog stays open when the file could not be written.</summary>
        private void SaveFromDialog(SaveFileDialog dlg, CancelEventArgs e, Action<FileStream> save, Action<string> setPath)
        {
            string path = dlg.FileName;
            if (string.IsNullOrEmpty(path)) return; // told twice, see OpenFromDialog
            if (path.EndsWith(".lfs.esl", StringComparison.OrdinalIgnoreCase)) path = path.Substring(0, path.Length - 4); // the dialog added its own extension
            if (!TrySaveFile(path, save))
            {
                e.Cancel = true;
                return;
            }
            setPath?.Invoke(path);
        }

        /// <summary>Opens the save dialog in the folder of the current file, with its name filled in. False when cancelled.</summary>
        private bool ShowSaveAs(SaveFileDialog dlg, string currentPath, string fileType)
        {
            SetInitialDirectory(dlg, fileType);
            dlg.FileName = null; // "" is not a legal path for some versions of .NET
            if (!string.IsNullOrEmpty(currentPath))
            {
                // folder and name separately: a full path in FileName is not understood by every dialog (Wine)
                string folder = Path.GetDirectoryName(currentPath);
                if (Directory.Exists(folder)) dlg.InitialDirectory = folder;
                dlg.FileName = Path.GetFileName(currentPath);
            }
            return dlg.ShowDialog() == DialogResult.OK;
        }

        private void SaveNewAgeFile(string filePath, Action<FileStream> saveFunc, SaveFileDialog dlg, string fileType)
        {
            if (!string.IsNullOrEmpty(filePath) && TrySaveFile(filePath, saveFunc)) return;
            if (!ShowSaveAs(dlg, filePath, fileType)) unsavedFiles++;
        }

        private void toolStripMenuItemSaveDSE_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathDSE,     FileManager.SaveFileDSE,     saveFileDialogDSE, "DSE"); }
        private void toolStripMenuItemSaveFSE_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathFSE,     FileManager.SaveFileFSE,     saveFileDialogFSE, "FSE"); }
        private void toolStripMenuItemSaveSAR_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathSAR,     FileManager.SaveFileSAR,     saveFileDialogSAR, "SAR"); }
        private void toolStripMenuItemSaveEAR_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathEAR,     FileManager.SaveFileEAR,     saveFileDialogEAR, "EAR"); }
        private void toolStripMenuItemSaveEMI_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathEMI,     FileManager.SaveFileEMI,     saveFileDialogEMI, "EMI"); }
        private void toolStripMenuItemSaveAVL_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathAVL,     FileManager.SaveFileAVL,     saveFileDialogAVL, "AVL"); }
        private void toolStripMenuItemSaveSMX_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathSMX,     FileManager.SaveFileSMX,     saveFileDialogSMX, "SMX"); }
        private void toolStripMenuItemSaveCAM_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathCAM,     FileManager.SaveFileCAM,     saveFileDialogCAM, "CAM"); }
        private void toolStripMenuItemSaveRTP_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathRTP,     FileManager.SaveFileRTP,     saveFileDialogRTP, "RTP"); }
        private void toolStripMenuItemSaveESE_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathESE,     FileManager.SaveFileESE,     saveFileDialogESE, "ESE"); }
        private void toolStripMenuItemSaveLIT_Click(object sender, EventArgs e)     { SaveNewAgeFile(Globals.FilePathLIT,     FileManager.SaveFileLIT,     saveFileDialogLIT, "LIT"); }
        private void toolStripMenuItemSaveEFFBLOB_Click(object sender, EventArgs e) { SaveNewAgeFile(Globals.FilePathEFFBLOB, FileManager.SaveFileEFFBLOB, saveFileDialogEFFBLOB, "EFF"); }

        private void toolStripMenuItemSaveAsDSE_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogDSE, Globals.FilePathDSE, "DSE"); }
        private void toolStripMenuItemSaveAsFSE_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogFSE, Globals.FilePathFSE, "FSE"); }
        private void toolStripMenuItemSaveAsSAR_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogSAR, Globals.FilePathSAR, "SAR"); }
        private void toolStripMenuItemSaveAsEAR_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogEAR, Globals.FilePathEAR, "EAR"); }
        private void toolStripMenuItemSaveAsEMI_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogEMI, Globals.FilePathEMI, "EMI"); }
        private void toolStripMenuItemSaveAsESE_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogESE, Globals.FilePathESE, "ESE"); }
        private void toolStripMenuItemSaveAsLIT_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogLIT, Globals.FilePathLIT, "LIT"); }
        private void toolStripMenuItemSaveAsEFFBLOB_Click(object sender, EventArgs e) { ShowSaveAs(saveFileDialogEFFBLOB, Globals.FilePathEFFBLOB, "EFF"); }

        private void saveFileDialogDSE_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogDSE, e, FileManager.SaveFileDSE, p => Globals.FilePathDSE = p); }
        private void saveFileDialogFSE_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogFSE, e, FileManager.SaveFileFSE, p => Globals.FilePathFSE = p); }
        private void saveFileDialogSAR_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogSAR, e, FileManager.SaveFileSAR, p => Globals.FilePathSAR = p); }
        private void saveFileDialogEAR_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogEAR, e, FileManager.SaveFileEAR, p => Globals.FilePathEAR = p); }
        private void saveFileDialogEMI_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogEMI, e, FileManager.SaveFileEMI, p => Globals.FilePathEMI = p); }
        private void saveFileDialogAVL_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogAVL, e, FileManager.SaveFileAVL, p => Globals.FilePathAVL = p); }
        private void saveFileDialogSMX_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogSMX, e, FileManager.SaveFileSMX, p => Globals.FilePathSMX = p); }
        private void saveFileDialogCAM_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogCAM, e, FileManager.SaveFileCAM, p => Globals.FilePathCAM = p); }
        private void saveFileDialogRTP_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogRTP, e, FileManager.SaveFileRTP, p => Globals.FilePathRTP = p); }
        private void saveFileDialogESE_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogESE, e, FileManager.SaveFileESE, p => Globals.FilePathESE = p); }
        private void saveFileDialogLIT_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogLIT, e, FileManager.SaveFileLIT, p => Globals.FilePathLIT = p); }
        private void saveFileDialogEFFBLOB_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogEFFBLOB, e, FileManager.SaveFileEFFBLOB, p => Globals.FilePathEFFBLOB = p); }

        private void toolStripMenuItemSaveDirectories_DropDownOpening(object sender, EventArgs e)
        {
            toolStripMenuItemDiretory_ESL.Text = Lang.GetText(eLang.DiretoryESL) + " " + Globals.FilePathESL;
            toolStripMenuItemDiretory_ETS.Text = Lang.GetText(eLang.DiretoryETS) + " " + Globals.FilePathETS;
            toolStripMenuItemDiretory_ITA.Text = Lang.GetText(eLang.DiretoryITA) + " " + Globals.FilePathITA;
            toolStripMenuItemDiretory_AEV.Text = Lang.GetText(eLang.DiretoryAEV) + " " + Globals.FilePathAEV;
            toolStripMenuItemDiretory_DSE.Text = Lang.GetText(eLang.DiretoryDSE) + " " + Globals.FilePathDSE;
            toolStripMenuItemDiretory_FSE.Text = Lang.GetText(eLang.DiretoryFSE) + " " + Globals.FilePathFSE;
            toolStripMenuItemDiretory_SAR.Text = Lang.GetText(eLang.DiretorySAR) + " " + Globals.FilePathSAR;
            toolStripMenuItemDiretory_EAR.Text = Lang.GetText(eLang.DiretoryEAR) + " " + Globals.FilePathEAR;
            toolStripMenuItemDiretory_EMI.Text = Lang.GetText(eLang.DiretoryEMI) + " " + Globals.FilePathEMI;
            toolStripMenuItemDiretory_ESE.Text = Lang.GetText(eLang.DiretoryESE) + " " + Globals.FilePathESE;
            toolStripMenuItemDiretory_LIT.Text = Lang.GetText(eLang.DiretoryLIT) + " " + Globals.FilePathLIT;
            toolStripMenuItemDiretory_EFFBLOB.Text = Lang.GetText(eLang.DiretoryEFFBLOB) + " " + Globals.FilePathEFFBLOB;
        }

        #endregion

        #region Gerenciamento de arquivos //Save Convert

        private void toolStripMenuItemSaveConverter_DropDownOpening(object sender, EventArgs e)
        {
            toolStripMenuItemSaveConverterETS.Enabled = DataBase.FileETS != null;
            toolStripMenuItemSaveConverterITA.Enabled = DataBase.FileITA != null;
            toolStripMenuItemSaveConverterAEV.Enabled = DataBase.FileAEV != null;

            if (DataBase.FileETS != null && DataBase.FileETS.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveConverterETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterETS_UHD);
            }
            else if (DataBase.FileETS != null && DataBase.FileETS.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveConverterETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterETS_Classic);
            }
            else
            {
                toolStripMenuItemSaveConverterETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterETS);
            }

            if (DataBase.FileITA != null && DataBase.FileITA.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveConverterITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterITA_UHD);
            }
            else if (DataBase.FileITA != null && DataBase.FileITA.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveConverterITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterITA_Classic);
            }
            else
            {
                toolStripMenuItemSaveConverterITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterITA);
            }

            if (DataBase.FileAEV != null && DataBase.FileAEV.GetRe4Version == Re4Version.Classic)
            {
                toolStripMenuItemSaveConverterAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterAEV_UHD);
            }
            else if (DataBase.FileAEV != null && DataBase.FileAEV.GetRe4Version == Re4Version.UHD)
            {
                toolStripMenuItemSaveConverterAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterAEV_Classic);
            }
            else
            {
                toolStripMenuItemSaveConverterAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterAEV);
            }
        }

        private void toolStripMenuItemSaveConverterETS_Click(object sender, EventArgs e)
        {
            saveFileDialogConvertETS.ShowDialog();
        }

        private void toolStripMenuItemSaveConverterITA_Click(object sender, EventArgs e)
        {
            saveFileDialogConvertITA.ShowDialog();
        }

        private void toolStripMenuItemSaveConverterAEV_Click(object sender, EventArgs e)
        {
            saveFileDialogConvertAEV.ShowDialog();
        }

        private void saveFileDialogConvertETS_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogConvertETS, e, FileManager.SaveConvertFileETS, null); }

        private void saveFileDialogConvertITA_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogConvertITA, e, FileManager.SaveConvertFileITA, null); }

        private void saveFileDialogConvertAEV_FileOk(object sender, CancelEventArgs e) { SaveFromDialog(saveFileDialogConvertAEV, e, FileManager.SaveConvertFileAEV, null); }


        #endregion




        #region MainForm events/ metodos


        private void StartUpdateTranslation()
        {
            UpdateMapMenuTexts();
            UpdateCollisionCornerTexts();
            // these exist before the language file is loaded
            if (toolStripMenuItemFpsLimit != null)
            {
                toolStripMenuItemFpsLimit.Text = Lang.T(toolStripMenuItemFpsLimit.Text);
                foreach (ToolStripMenuItem item in toolStripMenuItemFpsLimit.DropDownItems) item.Text = Lang.T(item.Text);
            }
            foreach (FileDialog dialog in new FileDialog[] {
                openFileDialogESL, openFileDialogETS, openFileDialogITA, openFileDialogAEV, openFileDialogDSE, openFileDialogFSE, openFileDialogSAR, openFileDialogEAR,
                openFileDialogEMI, openFileDialogAVL, openFileDialogSMX, openFileDialogCAM, openFileDialogRTP, openFileDialogESE, openFileDialogLIT, openFileDialogEFFBLOB,
                saveFileDialogESL, saveFileDialogETS, saveFileDialogITA, saveFileDialogAEV, saveFileDialogDSE, saveFileDialogFSE, saveFileDialogSAR, saveFileDialogEAR,
                saveFileDialogEMI, saveFileDialogAVL, saveFileDialogSMX, saveFileDialogCAM, saveFileDialogRTP, saveFileDialogESE, saveFileDialogLIT, saveFileDialogEFFBLOB,
                saveFileDialogConvertETS, saveFileDialogConvertITA, saveFileDialogConvertAEV })
            {
                dialog.Title = Lang.T(dialog.Title);
            }
            // menu principal
            toolStripMenuItemFile.Text = Lang.GetText(eLang.toolStripMenuItemFile);
            toolStripMenuItemEdit.Text = Lang.GetText(eLang.toolStripMenuItemEdit);
            toolStripMenuItemView.Text = Lang.GetText(eLang.toolStripMenuItemView);
            toolStripMenuItemMisc.Text = Lang.GetText(eLang.toolStripMenuItemMisc);
            toolStripMenuItemSelectRoom.Text = Lang.GetTextOr(eLang.SelectRoom, "Select Room");
            //submenu File
            toolStripMenuItemNewFile.Text = Lang.GetText(eLang.toolStripMenuItemNewFile);
            toolStripMenuItemOpen.Text = Lang.GetText(eLang.toolStripMenuItemOpen);
            toolStripMenuItemSave.Text = Lang.GetText(eLang.toolStripMenuItemSave);
            toolStripMenuItemSaveAs.Text = Lang.GetText(eLang.toolStripMenuItemSaveAs);
            toolStripMenuItemSaveConverter.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverter);
            toolStripMenuItemClear.Text = Lang.GetText(eLang.toolStripMenuItemClear);
            toolStripMenuItemClose.Text = Lang.GetText(eLang.toolStripMenuItemClose);
            // subsubmenu New
            toolStripMenuItemNewESL.Text = Lang.GetText(eLang.toolStripMenuItemNewESL);
            toolStripMenuItemNewETS_Classic.Text = Lang.GetText(eLang.toolStripMenuItemNewETS_Classic);
            toolStripMenuItemNewITA_Classic.Text = Lang.GetText(eLang.toolStripMenuItemNewITA_Classic);
            toolStripMenuItemNewAEV_Classic.Text = Lang.GetText(eLang.toolStripMenuItemNewAEV_Classic);
            toolStripMenuItemNewETS_UHD.Text = Lang.GetText(eLang.toolStripMenuItemNewETS_UHD);
            toolStripMenuItemNewITA_UHD.Text = Lang.GetText(eLang.toolStripMenuItemNewITA_UHD);
            toolStripMenuItemNewAEV_UHD.Text = Lang.GetText(eLang.toolStripMenuItemNewAEV_UHD);
            // subsubmenu Open
            toolStripMenuItemOpenESL.Text = Lang.GetText(eLang.toolStripMenuItemOpenESL);
            toolStripMenuItemOpenETS_Classic.Text = Lang.GetText(eLang.toolStripMenuItemOpenETS_Classic);
            toolStripMenuItemOpenITA_Classic.Text = Lang.GetText(eLang.toolStripMenuItemOpenITA_Classic);
            toolStripMenuItemOpenAEV_Classic.Text = Lang.GetText(eLang.toolStripMenuItemOpenAEV_Classic);
            toolStripMenuItemOpenETS_UHD.Text = Lang.GetText(eLang.toolStripMenuItemOpenETS_UHD);
            toolStripMenuItemOpenITA_UHD.Text = Lang.GetText(eLang.toolStripMenuItemOpenITA_UHD);
            toolStripMenuItemOpenAEV_UHD.Text = Lang.GetText(eLang.toolStripMenuItemOpenAEV_UHD);
            // subsubmenu Save
            toolStripMenuItemSaveESL.Text = Lang.GetText(eLang.toolStripMenuItemSaveESL);
            toolStripMenuItemSaveETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveETS);
            toolStripMenuItemSaveITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveITA);
            toolStripMenuItemSaveAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveAEV);
            toolStripMenuItemSaveDirectories.Text = Lang.GetText(eLang.toolStripMenuItemSaveDirectories);
            // subsubmenu Save As...
            toolStripMenuItemSaveAsESL.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsESL);
            toolStripMenuItemSaveAsETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsETS);
            toolStripMenuItemSaveAsITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsITA);
            toolStripMenuItemSaveAsAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsAEV);
            // subsubmenu Save As (Convert)
            toolStripMenuItemSaveConverterETS.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterETS);
            toolStripMenuItemSaveConverterITA.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterITA);
            toolStripMenuItemSaveConverterAEV.Text = Lang.GetText(eLang.toolStripMenuItemSaveConverterAEV);
            // subsubmenu Clear
            toolStripMenuItemClearESL.Text = Lang.GetText(eLang.toolStripMenuItemClearESL);
            toolStripMenuItemClearETS.Text = Lang.GetText(eLang.toolStripMenuItemClearETS);
            toolStripMenuItemClearITA.Text = Lang.GetText(eLang.toolStripMenuItemClearITA);
            toolStripMenuItemClearAEV.Text = Lang.GetText(eLang.toolStripMenuItemClearAEV);

            // sub menu edit
            toolStripMenuItemAddNewObj.Text = Lang.GetText(eLang.toolStripMenuItemAddNewObj);
            toolStripMenuItemDeleteSelectedObj.Text = Lang.GetText(eLang.toolStripMenuItemDeleteSelectedObj);
            toolStripMenuItemMoveUp.Text = Lang.GetText(eLang.toolStripMenuItemMoveUp);
            toolStripMenuItemMoveDown.Text = Lang.GetText(eLang.toolStripMenuItemMoveDown);
            toolStripMenuItemSearch.Text = Lang.GetText(eLang.toolStripMenuItemSearch);

            // sub menu Misc
            toolStripMenuItemOptions.Text = Lang.GetText(eLang.toolStripMenuItemOptions);
            toolStripMenuItemCredits.Text = Lang.GetText(eLang.toolStripMenuItemCredits);

            // sub menu View
            toolStripMenuItemHideRoomModel.Text = Lang.GetText(eLang.toolStripMenuItemHideRoomModel);
            toolStripMenuItemHideEnemyESL.Text = Lang.GetText(eLang.toolStripMenuItemHideEnemyESL);
            toolStripMenuItemHideEtcmodelETS.Text = Lang.GetText(eLang.toolStripMenuItemHideEtcmodelETS);
            toolStripMenuItemHideItemsITA.Text = Lang.GetText(eLang.toolStripMenuItemHideItemsITA);
            toolStripMenuItemHideEventsAEV.Text = Lang.GetText(eLang.toolStripMenuItemHideEventsAEV);
            toolStripMenuItemSubMenuEnemy.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuEnemy);
            toolStripMenuItemSubMenuItem.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuItem);
            toolStripMenuItemSubMenuSpecial.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuSpecial);
            toolStripMenuItemSubMenuEtcModel.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuEtcModel);
            toolStripMenuItemNodeDisplayNameInHex.Text = Lang.GetText(eLang.toolStripMenuItemNodeDisplayNameInHex);
            toolStripMenuItemResetCamera.Text = Lang.GetText(eLang.toolStripMenuItemResetCamera);
            toolStripMenuItemRefresh.Text = Lang.GetText(eLang.toolStripMenuItemRefresh);

            // sub menus de view
            toolStripMenuItemHideDesabledEnemy.Text = Lang.GetText(eLang.toolStripMenuItemHideDesabledEnemy);
            toolStripMenuItemShowOnlyDefinedRoom.Text = Lang.GetText(eLang.toolStripMenuItemShowOnlyDefinedRoom);
            toolStripMenuItemAutoDefineRoom.Text = Lang.GetText(eLang.toolStripMenuItemAutoDefineRoom);
            toolStripMenuItemItemPositionAtAssociatedObjectLocation.Text = Lang.GetText(eLang.toolStripMenuItemItemPositionAtAssociatedObjectLocation);
            toolStripMenuItemHideItemTriggerZone.Text = Lang.GetText(eLang.toolStripMenuItemHideItemTriggerZone);
            toolStripMenuItemHideItemTriggerRadius.Text = Lang.GetText(eLang.toolStripMenuItemHideItemTriggerRadius);
            toolStripMenuItemShowAuraTypeInGame.Text = Lang.GetText(eLang.toolStripMenuItemShowAuraTypeInGame);
            toolStripMenuItemChangeSnakeModel.Text = Lang.GetText(eLang.toolStripMenuItemChangeSnakeModel);
            toolStripMenuItemMoveToZero.Text = Lang.GetText(eLang.toolStripMenuItemMoveToZero);
            toolStripMenuItemSetRotZero.Text = Lang.GetText(eLang.toolStripMenuItemSetRotZero);
            toolStripMenuItemLitType6ToCamera.Text = Lang.GetText(eLang.toolStripMenuItemLitType6ToCamera);
            RefreshShortcutHints();
            toolStripMenuItemSnakeOption.Text = Lang.GetText(eLang.toolStripMenuItemSnakeOption);
            toolStripMenuItemChangeNameInTree.Text = Lang.GetText(eLang.toolStripMenuItemChangeNameInTree);
            toolStripMenuItemSubMenuAvl.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuAvl);
            toolStripMenuItemAvlPlaceAtAevLocation.Text = Lang.GetText(eLang.toolStripMenuItemAvlPlaceAtAevLocation);
            toolStripMenuItemAvlReplaceWithItemModel.Text = Lang.GetText(eLang.toolStripMenuItemAvlReplaceWithItemModel);
            toolStripMenuItemHideSpecialTriggerZone.Text = Lang.GetText(eLang.toolStripMenuItemHideSpecialTriggerZone);
            toolStripMenuItemHideExtraObjs.Text = Lang.GetText(eLang.toolStripMenuItemHideExtraObjs);
            toolStripMenuItemHideOnlyWarpDoor.Text = Lang.GetText(eLang.toolStripMenuItemHideOnlyWarpDoor);
            toolStripMenuItemHideExtraExceptWarpDoor.Text = Lang.GetText(eLang.toolStripMenuItemHideExtraExceptWarpDoor);
            toolStripMenuItemUseMoreSpecialColors.Text = Lang.GetText(eLang.toolStripMenuItemUseMoreSpecialColors);
            toolStripMenuItemTriggerZoneCorners.Text = Lang.GetText(eLang.toolStripMenuItemTriggerZoneCorners);
            toolStripMenuItemBadLocks.Text = Lang.GetText(eLang.toolStripMenuItemBadLocks);
            toolStripMenuItemEtcModelUseScale.Text = Lang.GetText(eLang.toolStripMenuItemEtcModelUseScale);
            toolStripMenuItemEnableEnemySpeedScale.Text = Lang.GetText(eLang.toolStripMenuItemEnableEnemySpeedScale);
            if (toolStripMenuItemShowScaleEnemy != null) { toolStripMenuItemShowScaleEnemy.Text = Lang.GetText(eLang.toolStripMenuItemShowScaleEnemy); }
            RefreshEnemyAnimationMenuText();
            toolStripMenuItemEnableEtsModelScale.Text = Lang.GetText(eLang.toolStripMenuItemEnableEtsModelScale);
            toolStripMenuItemSubMenuPlayerOptions.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuPlayerOptions);
            toolStripMenuItemSubMenuLightOptions.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuLightOptions);
            toolStripMenuItemShowInGameLight.Text = Lang.GetText(eLang.toolStripMenuItemShowInGameLight);
            toolStripMenuItemAnimateLights.Text = Lang.GetText(eLang.toolStripMenuItemAnimateLights);
            toolStripMenuItemLitScreenFilter.Text = Lang.GetText(eLang.toolStripMenuItemLitScreenFilter);
            toolStripMenuItemSubMenuSmxOptions.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuSmxOptions);
            toolStripMenuItemEnableSmxMotion.Text = Lang.GetText(eLang.toolStripMenuItemEnableSmxMotion);
            toolStripMenuItemSmxLightThisObject.Text = Lang.GetText(eLang.toolStripMenuItemSmxLightThisObject);
            toolStripMenuItemSmxDontLightThisObject.Text = Lang.GetText(eLang.toolStripMenuItemSmxDontLightThisObject);
            toolStripMenuItemChangeLeonSpawn.Text = Lang.GetText(eLang.toolStripMenuItemChangeLeonSpawn);
            toolStripMenuItemSaveLeonSpawn.Text = Lang.GetText(eLang.toolStripMenuItemSaveLeonSpawn);
            if (DataBase.NodeLeonSpawn != null) DataBase.NodeLeonSpawn.Text = Lang.GetText(eLang.NodeLeonSpawn);

            //save and open windows
            openFileDialogAEV.Title = Lang.GetText(eLang.openFileDialogAEV);
            openFileDialogESL.Title = Lang.GetText(eLang.openFileDialogESL);
            openFileDialogETS.Title = Lang.GetText(eLang.openFileDialogETS);
            openFileDialogITA.Title = Lang.GetText(eLang.openFileDialogITA);
            saveFileDialogAEV.Title = Lang.GetText(eLang.saveFileDialogAEV);
            saveFileDialogConvertAEV.Title = Lang.GetText(eLang.saveFileDialogConvertAEV);
            saveFileDialogConvertETS.Title = Lang.GetText(eLang.saveFileDialogConvertETS);
            saveFileDialogConvertITA.Title = Lang.GetText(eLang.saveFileDialogConvertITA);
            saveFileDialogESL.Title = Lang.GetText(eLang.saveFileDialogESL);
            saveFileDialogETS.Title = Lang.GetText(eLang.saveFileDialogETS);
            saveFileDialogITA.Title = Lang.GetText(eLang.saveFileDialogITA);

            // --- auto-synced with Designer.cs: controls added/renamed after the
            //     original translation-refresh list was written (see Udas, Hide*,
            //     Project, SaveAll/ClearAll, Profile, Shortcuts, Performance label,
            //     EFF model-link, Move to Camera, Welcome panel) ---
            toolStripMenuItemProject.Text = Lang.GetText(eLang.toolStripMenuItemProject);
            toolStripMenuItemOpenProject.Text = Lang.GetText(eLang.toolStripMenuItemOpenProject);
            toolStripMenuItemSaveProject.Text = Lang.GetText(eLang.toolStripMenuItemSaveProject);
            toolStripMenuItemNewAVL.Text = Lang.GetText(eLang.toolStripMenuItemNewAVL);
            toolStripMenuItemNewSMX.Text = Lang.GetText(eLang.toolStripMenuItemNewSMX);
            toolStripMenuItemSaveAll.Text = Lang.GetText(eLang.toolStripMenuItemSaveAll);
            toolStripMenuItemClearAll.Text = Lang.GetText(eLang.toolStripMenuItemClearAll);
            toolStripMenuItemUdas.Text = Lang.GetText(eLang.toolStripMenuItemUdas);
            toolStripMenuItemUdasExtract.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtract);
            toolStripMenuItemUdasExtractMap.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtractMap);
            toolStripMenuItemUdasExtractAllMaps.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtractAllMaps);
            toolStripMenuItemUdasExtractVillage.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtractVillage);
            toolStripMenuItemUdasExtractCastle.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtractCastle);
            toolStripMenuItemUdasExtractIsland.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtractIsland);
            toolStripMenuItemUdasExtractMercenaries.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtractMercenaries);
            toolStripMenuItemUdasExtractSeparateWays.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtractSeparateWays);
            toolStripMenuItemUdasExtractFolder.Text = Lang.GetText(eLang.toolStripMenuItemUdasExtractFolder);
            toolStripMenuItemUdasRepack.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepack);
            toolStripMenuItemUdasRepackMap.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepackMap);
            toolStripMenuItemUdasRepackAllMaps.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepackAllMaps);
            toolStripMenuItemUdasRepackVillage.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepackVillage);
            toolStripMenuItemUdasRepackCastle.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepackCastle);
            toolStripMenuItemUdasRepackIsland.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepackIsland);
            toolStripMenuItemUdasRepackMercenaries.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepackMercenaries);
            toolStripMenuItemUdasRepackSeparateWays.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepackSeparateWays);
            toolStripMenuItemUdasRepackFolder.Text = Lang.GetText(eLang.toolStripMenuItemUdasRepackFolder);
            if (toolStripMenuItemUdasCompressLfs != null) toolStripMenuItemUdasCompressLfs.Text = Lang.GetText(eLang.toolStripMenuItemUdasCompressLfs);
            toolStripMenuItemDuplicateObj.Text = Lang.GetText(eLang.toolStripMenuItemDuplicateObj);
            toolStripMenuItemHideOptionsSubMenu.Text = Lang.GetText(eLang.toolStripMenuItemHideOptionsSubMenu);
            toolStripMenuItemProfileSubMenu.Text = Lang.GetText(eLang.toolStripMenuItemPresets);
            toolStripMenuItemSavePreset.Text = Lang.GetText(eLang.toolStripMenuItemSavePreset);
            toolStripMenuItemHideDSE.Text = Lang.GetText(eLang.toolStripMenuItemHideDSE);
            toolStripMenuItemHideFSE.Text = Lang.GetText(eLang.toolStripMenuItemHideFSE);
            toolStripMenuItemHideSAR.Text = Lang.GetText(eLang.toolStripMenuItemHideSAR);
            toolStripMenuItemHideEAR.Text = Lang.GetText(eLang.toolStripMenuItemHideEAR);
            toolStripMenuItemHideEMI.Text = Lang.GetText(eLang.toolStripMenuItemHideEMI);
            toolStripMenuItemHideAVL.Text = Lang.GetText(eLang.toolStripMenuItemHideAVL);
            toolStripMenuItemHideSMX.Text = Lang.GetText(eLang.toolStripMenuItemHideSMX);
            toolStripMenuItemHideCAM.Text = Lang.GetText(eLang.toolStripMenuItemHideCAM);
            toolStripMenuItemHideRTP.Text = Lang.GetText(eLang.toolStripMenuItemHideRTP);
            toolStripMenuItemHideESE.Text = Lang.GetText(eLang.toolStripMenuItemHideESE);
            toolStripMenuItemHideLITGroups.Text = Lang.GetText(eLang.toolStripMenuItemHideLITGroups);
            toolStripMenuItemHideLITEntrys.Text = Lang.GetText(eLang.toolStripMenuItemHideLITEntrys);
            toolStripMenuItemHideEFFBLOB.Text = Lang.GetText(eLang.toolStripMenuItemHideEFFBLOB);
            toolStripMenuItemSubMenuEffOption.Text = Lang.GetText(eLang.toolStripMenuItemSubMenuEffOption);
            toolStripMenuItemEffChangeModelLinkedWithTable4.Text = Lang.GetText(eLang.toolStripMenuItemEffChangeModelLinkedWithTable4);
            toolStripMenuItemShowInGameEff.Text = Lang.GetText(eLang.toolStripMenuItemShowInGameEff);
            toolStripMenuItemHideEffScreen.Text = Lang.GetText(eLang.toolStripMenuItemHideEffScreen);
            toolStripMenuItemAnimateEff.Text = Lang.GetText(eLang.toolStripMenuItemAnimateEff);
            toolStripMenuItemEffPlayback.Text = Lang.GetText(eLang.toolStripMenuItemEffPlayback);
            toolStripMenuItemMoveToCamera.Text = Lang.GetText(eLang.toolStripMenuItemMoveToCamera);
            toolStripMenuItemMoveWithCamera.Text = Lang.GetText(eLang.toolStripMenuItemMoveWithCamera);
            if (orientationControl != null)
            {
                orientationControl.GizmoModeLabel.Text = Lang.GetText(eLang.OrientationControlLabelGizmoMode);
                ComboBox orientation = orientationControl.OrientationComboBox;
                int orientationIndex = orientation.SelectedIndex;
                orientation.SelectedIndexChanged -= OrientationComboBox_SelectedIndexChanged;
                orientation.Items[0] = Lang.T("Local");
                orientation.Items[1] = Lang.T("Global");
                orientation.SelectedIndex = orientationIndex;
                orientation.SelectedIndexChanged += OrientationComboBox_SelectedIndexChanged;
                orientationControl.OrientationTitleLabel.Text = Lang.GetText(eLang.AdvertisingLabelOrientationTitle);
                orientationControl.AutoSizeCheckBox.Text = Lang.GetText(eLang.OrientationControlAutoSize);
            }
            toolStripMenuItemWelcomePanel.Text = Lang.GetText(eLang.toolStripMenuItemWelcomePanel);
            toolStripMenuItemShortcuts.Text = Lang.GetText(eLang.toolStripMenuItemShortcuts);
            toolStripLabelPerformance.Text = Lang.GetText(eLang.toolStripLabelPerformance);
            toolStripMenuItemOpenDSE.Text = Lang.GetText(eLang.toolStripMenuItemOpenDSE);
            toolStripMenuItemOpenFSE.Text = Lang.GetText(eLang.toolStripMenuItemOpenFSE);
            toolStripMenuItemOpenSAR.Text = Lang.GetText(eLang.toolStripMenuItemOpenSAR);
            toolStripMenuItemOpenEAR.Text = Lang.GetText(eLang.toolStripMenuItemOpenEAR);
            toolStripMenuItemOpenEMI.Text = Lang.GetText(eLang.toolStripMenuItemOpenEMI);
            toolStripMenuItemOpenAVL.Text = Lang.GetText(eLang.toolStripMenuItemOpenAVL);
            toolStripMenuItemOpenSMX.Text = Lang.GetText(eLang.toolStripMenuItemOpenSMX);
            toolStripMenuItemOpenCAM.Text = Lang.GetText(eLang.toolStripMenuItemOpenCAM);
            toolStripMenuItemOpenRTP.Text = Lang.GetText(eLang.toolStripMenuItemOpenRTP);
            toolStripMenuItemOpenESE.Text = Lang.GetText(eLang.toolStripMenuItemOpenESE);
            toolStripMenuItemOpenLIT.Text = Lang.GetText(eLang.toolStripMenuItemOpenLIT);
            toolStripMenuItemOpenEFFBLOB.Text = Lang.GetText(eLang.toolStripMenuItemOpenEFFBLOB);
            toolStripMenuItemSaveDSE.Text = Lang.GetText(eLang.toolStripMenuItemSaveDSE);
            toolStripMenuItemSaveFSE.Text = Lang.GetText(eLang.toolStripMenuItemSaveFSE);
            toolStripMenuItemSaveSAR.Text = Lang.GetText(eLang.toolStripMenuItemSaveSAR);
            toolStripMenuItemSaveEAR.Text = Lang.GetText(eLang.toolStripMenuItemSaveEAR);
            toolStripMenuItemSaveEMI.Text = Lang.GetText(eLang.toolStripMenuItemSaveEMI);
            toolStripMenuItemSaveAVL.Text = Lang.GetText(eLang.toolStripMenuItemSaveAVL);
            toolStripMenuItemSaveSMX.Text = Lang.GetText(eLang.toolStripMenuItemSaveSMX);
            toolStripMenuItemSaveCAM.Text = Lang.GetText(eLang.toolStripMenuItemSaveCAM);
            toolStripMenuItemSaveRTP.Text = Lang.GetText(eLang.toolStripMenuItemSaveRTP);
            toolStripMenuItemSaveESE.Text = Lang.GetText(eLang.toolStripMenuItemSaveESE);
            toolStripMenuItemSaveLIT.Text = Lang.GetText(eLang.toolStripMenuItemSaveLIT);
            toolStripMenuItemSaveEFFBLOB.Text = Lang.GetText(eLang.toolStripMenuItemSaveEFFBLOB);
            toolStripMenuItemSaveAsDSE.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsDSE);
            toolStripMenuItemSaveAsFSE.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsFSE);
            toolStripMenuItemSaveAsSAR.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsSAR);
            toolStripMenuItemSaveAsEAR.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsEAR);
            toolStripMenuItemSaveAsEMI.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsEMI);
            toolStripMenuItemSaveAsAVL.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsAVL);
            toolStripMenuItemSaveAsSMX.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsSMX);
            toolStripMenuItemSaveAsCAM.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsCAM);
            toolStripMenuItemSaveAsRTP.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsRTP);
            toolStripMenuItemSaveAsESE.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsESE);
            toolStripMenuItemSaveAsLIT.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsLIT);
            toolStripMenuItemSaveAsEFFBLOB.Text = Lang.GetText(eLang.toolStripMenuItemSaveAsEFFBLOB);
            toolStripMenuItemClearDSE.Text = Lang.GetText(eLang.toolStripMenuItemClearDSE);
            toolStripMenuItemClearFSE.Text = Lang.GetText(eLang.toolStripMenuItemClearFSE);
            toolStripMenuItemClearSAR.Text = Lang.GetText(eLang.toolStripMenuItemClearSAR);
            toolStripMenuItemClearEAR.Text = Lang.GetText(eLang.toolStripMenuItemClearEAR);
            toolStripMenuItemClearEMI.Text = Lang.GetText(eLang.toolStripMenuItemClearEMI);
            toolStripMenuItemClearAVL.Text = Lang.GetText(eLang.toolStripMenuItemClearAVL);
            toolStripMenuItemClearSMX.Text = Lang.GetText(eLang.toolStripMenuItemClearSMX);
            toolStripMenuItemClearCAM.Text = Lang.GetText(eLang.toolStripMenuItemClearCAM);
            toolStripMenuItemClearRTP.Text = Lang.GetText(eLang.toolStripMenuItemClearRTP);
            toolStripMenuItemClearESE.Text = Lang.GetText(eLang.toolStripMenuItemClearESE);
            toolStripMenuItemClearLIT.Text = Lang.GetText(eLang.toolStripMenuItemClearLIT);
            toolStripMenuItemClearEFFBLOB.Text = Lang.GetText(eLang.toolStripMenuItemClearEFFBLOB);
        }

        #region Save Show options (View menu state)

        // View menu entries that are actions (not toggles): never saved/restored.
        private bool IsShowOptionAction(ToolStripMenuItem item)
        {
            return item == toolStripMenuItemResetCamera
                || item == toolStripMenuItemMoveToCamera
                || item == toolStripMenuItemMoveToZero
                || item == toolStripMenuItemSetRotZero
                || item == toolStripMenuItemEnableEnemySpeedScale // the state of the game's .ini, and a click asks before changing it
                || item == toolStripMenuItemEnableEtsModelScale
                || item == toolStripMenuItemRefresh;
        }

        private void EnumerateShowOptionItems(ToolStripItemCollection items, List<ToolStripMenuItem> result)
        {
            foreach (ToolStripItem it in items)
            {
                if (!(it is ToolStripMenuItem mi) || IsShowOptionAction(mi)) continue;
                if (mi.HasDropDownItems) EnumerateShowOptionItems(mi.DropDownItems, result);
                else result.Add(mi);
            }
        }

        /// <summary>Stores the checked state of every View menu toggle in the config (only when "Save Show options" is on).</summary>
        public void CollectShowOptionsState(bool writeFile = false)
        {
            if (!Globals.SaveShowOptions || Globals.BackupConfigs == null) return;
            var items = new List<ToolStripMenuItem>();
            EnumerateShowOptionItems(toolStripMenuItemView.DropDownItems, items);
            var state = new Dictionary<string, bool>();
            foreach (ToolStripMenuItem mi in items)
            {
                if (!string.IsNullOrEmpty(mi.Name)) state[mi.Name] = mi.Checked;
            }
            Globals.BackupConfigs.ShowOptionsState = state;
            if (writeFile)
            {
                try { Re4QuadExtremeEditor.src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs); } catch { }
            }
        }

        private bool restoringShowOptions; // the clicks come from the code below, not from the user

        /// <summary>Applies the saved View menu state by clicking the items whose state differs (runs the normal handlers).</summary>
        private void RestoreShowOptionsState()
        {
            if (!Globals.SaveShowOptions || Globals.BackupConfigs == null || Globals.BackupConfigs.ShowOptionsState == null) return;
            if (Globals.BackupConfigs.ShowOptionsState.Count == 0) return;

            SetViewOptions(Globals.BackupConfigs.ShowOptionsState);
        }

        private bool IsViewOptionOn(string name)
        {
            var items = new List<ToolStripMenuItem>();
            EnumerateShowOptionItems(toolStripMenuItemView.DropDownItems, items);
            return items.Any(i => i.Name == name && i.Checked);
        }

        private void SetViewOptions(Dictionary<string, bool> state)
        {
            var items = new List<ToolStripMenuItem>();
            EnumerateShowOptionItems(toolStripMenuItemView.DropDownItems, items);
            restoringShowOptions = true;
            foreach (ToolStripMenuItem mi in items)
            {
                bool saved;
                if (string.IsNullOrEmpty(mi.Name) || !state.TryGetValue(mi.Name, out saved)) continue;
                if (mi.Checked == saved || !mi.Enabled) continue;
                try { mi.PerformClick(); } catch (Exception) { }
            }
            restoringShowOptions = false;
            updateGL();
        }

        #endregion

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            using (Re4QuadExtremeEditor.src.Forms.ExitConfirmationForm exitForm = new Re4QuadExtremeEditor.src.Forms.ExitConfirmationForm(Globals.IsProjectActive, !SessionPathsEdited && Globals.BackupConfigs?.RestoreEditorSession == true,
                string.Join(", ", OpenMaps.Others.Select(map => map.Name))))
            {
                DialogResult dialogResult = exitForm.ShowDialog(this);

                if (dialogResult != DialogResult.OK)
                {
                    // Cancel (ou fechado via X da própria janela): não sai do programa.
                    e.Cancel = true;
                    return;
                }
                switch (exitForm.Result)
                {
                    case Re4QuadExtremeEditor.src.Class.Enums.ExitDialogResult.SaveProject:
                        if (!SaveActiveProjectDirectly())
                        {
                            e.Cancel = true;
                            return;
                        }
                        break;

                    case Re4QuadExtremeEditor.src.Class.Enums.ExitDialogResult.SaveAll:
                        try
                        {
                            SaveAllFiles(false, exitForm.SaveOtherMaps);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ex.Message, Lang.GetText(eLang.MessageBoxErrorTitle), MessageBoxButtons.OK, MessageBoxIcon.Error);
                            e.Cancel = true;
                            return;
                        }
                        if (unsavedFiles > 0)
                        {
                            // something is not on disk yet: do not close and lose it
                            e.Cancel = true;
                            return;
                        }
                        break;

                    case Re4QuadExtremeEditor.src.Class.Enums.ExitDialogResult.QuitWithoutSaving:
                        // não faz nada, só fecha
                        break;
                }

                e.Cancel = false;

                if (exitForm.RememberSession && Globals.BackupConfigs != null)
                {
                    Globals.BackupConfigs.RememberedSession = CaptureEditorSession();
                    Globals.BackupConfigs.RestoreEditorSession = true;
                }
                RememberViewportControls();
                CollectShowOptionsState();
                if (Globals.BackupConfigs != null)
                    Re4QuadExtremeEditor.src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs);

                if (renderLoopStarted)
                {
                    Application.Idle -= RenderLoop_Idle;
                    renderLoopStarted = false;
                }

                performanceTracker?.Dispose();
            }
        }


        /// <summary>Shows the current shortcuts next to Fly / Orbit and Move / Rotation / Scale (these are combo boxes, not menu items).</summary>
        private void RefreshShortcutHints()
        {
            UpdateCamButtons(true);
            cameraMove?.SetModeShortcutHints(SM.HintText("CameraFly"), SM.HintText("CameraOrbit"));
            orientationControl?.SetGizmoShortcutHints(SM.HintText("GizmoMove"), SM.HintText("GizmoRotate"), SM.HintText("GizmoScale"), GizmoModeComboBox_SelectedIndexChanged);
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            // entrada de teclas para açoes especiais
            cameraMove.isControlDown = e.Control;

            if (SM.Is("toolStripMenuItemAddNewObj", e) && !propertyGridObjs.ContainsFocus && !isMouseDown)
            {
                Control focus = ActiveControl;
                while (focus is ContainerControl container && container.ActiveControl != null)
                    focus = container.ActiveControl;
                if (!(focus is TextBoxBase) && !(focus is ComboBox))
                {
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                    ShowAddNewObject();
                    return;
                }
            }

            // a menu action the user bound to a bare key (WinForms ShortcutKeys does not accept those)
            if (SM.TryRunMenuShortcut(e, ActiveControl is TextBox || propertyGridObjs.ContainsFocus || isMouseDown))
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                return;
            }

            // Gizmo shortcuts are active outside text fields while the mouse is up.
            if (!isMouseDown && !(ActiveControl is TextBox) && !propertyGridObjs.ContainsFocus)
            {
                BlenderTool? gizmoTool = null;
                if (SM.Is("GizmoMove", e)) gizmoTool = BlenderTool.Move;
                else if (SM.Is("GizmoRotate", e)) gizmoTool = BlenderTool.Rotation;
                else if (SM.Is("GizmoScale", e)) gizmoTool = BlenderTool.Scale;
                if (gizmoTool.HasValue)
                {
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                    isSDown = false;
                    SetBlenderTool(gizmoTool.Value);
                    return;
                }
            }

            if (SM.Is("EditParts", e) && !isMouseDown && !(ActiveControl is TextBox) && !propertyGridObjs.Focused && Globals.EditMapMode)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                SetPartMode(!SmdParts.On);
                return;
            }

            bool redo = SM.Is("Redo", e);
            if (redo || SM.Is("Undo", e))
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                RunUndoRedo(redo);
                return;
            }

            // Ctrl+Shift+S -> Save Project (checked first: Shift also has Control set)
            if (SM.Is("SaveProject", e))
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                toolStripMenuItemSaveProject_Click(this, EventArgs.Empty);
                return;
            }

            // Ctrl+S -> Save All
            if (SM.Is("SaveAll", e))
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                toolStripMenuItemSaveAll_Click(this, EventArgs.Empty);
                return;
            }

            // Alt+1 -> Camera mode: Fly
            if (SM.Is("CameraFly", e))
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                cameraMove.SetCameraModeFly();
                return;
            }

            // Alt+2 -> Camera mode: Orbit (was "F", then "."; Alt+2 pairs with Alt+1 = Fly and never types a character).
            if (SM.Is("CameraOrbit", e))
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                cameraMove.SetCameraModeOrbit();
                return;
            }

            // Ctrl+E = Enter Camera View: toggles a first-person preview of the selected CAM
            // keyframe's own eye/target/FOV. Was plain "E" (matching the reference NewAge
            // project's ToggleEnterCamView key), changed to Ctrl+E to free up "E" itself.
            // No-op if nothing selected or the first selected object isn't a Camera - same
            // "first selected Object3D" convention TryGetGizmoPosition/TryGetGizmoRotation
            // already use elsewhere in this file.
            if (SM.Is("ToggleCamView", e) && !(ActiveControl is TextBox) && !propertyGridObjs.Focused)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                ToggleEnterCamView();
                return;
            }

            if (SM.Is("SnapCam", e) && !(ActiveControl is TextBox) && !propertyGridObjs.ContainsFocus)
            {
                e.SuppressKeyPress = e.Handled = true;
                SnapSelectedCamParts();
                return;
            }

            if (SM.Is("PlayCam", e) && !(ActiveControl is TextBox) && !propertyGridObjs.Focused)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                PlayCamAnimation();
                return;
            }

            // H = Hide/Show Selected: toggles DataBase.HiddenNodes for every currently selected
            // tree node (multi-select aware - toggles all of them, each independently). This is
            // per-object visibility, separate from the per-category Hide ESL/Hide ETS/etc. menu
            // toggles. TheRender.cs's per-object RenderXxx()/RenderXxx_ToSelect() pairs check
            // HiddenNodes before drawing/making an object pickable, so no explicit redraw call
            // is needed here - RenderLoop_Idle already invalidates glControl every frame.
            if (SM.Is("HideSelected", e) && !(ActiveControl is TextBox) && !propertyGridObjs.Focused)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                ToggleHideSelectedNodes();
                return;
            }

            // Ctrl+H = Literal Hide: unlike plain H (editor-only visibility), this edits the
            // object's real data so it's hidden/disabled inside the game itself.
            // Only ESL (Is Enable) and AEV (Active Type) are supported.
            if (SM.Is("LiteralHide", e) && !(ActiveControl is TextBox) && !propertyGridObjs.Focused)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                using (UndoManager.TrackSelected(Lang.T("Toggle in-game visibility"))) ToggleLiteralHideSelectedNodes();
                return;
            }

            // Ctrl+Shift+Delete = Clear All (Ctrl+P opens the presets; same as File > Clear > Clear All). Skipped while typing in a
            // TextBox or the PropertyGrid so normal text shortcuts keep working there.
            if (SM.Is("ClearAll", e) && !(ActiveControl is TextBox) && !propertyGridObjs.Focused)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                toolStripMenuItemClearAll_Click(this, EventArgs.Empty);
                return;
            }

            // Escape = leave Camera View if it's active (matches the reference project).
            if (e.KeyCode == Keys.Escape && TheRender.CameraViewState.Enabled)
            {
                LeaveCamView();
                return;
            }

            #region usado em propery
            // proibe a estrada de caracteres que não vão nos campos de numeros
            if (InPropertyGrid && propertyGridObjs.SelectedGridItem != null && propertyGridObjs.SelectedGridItem.PropertyDescriptor != null)
            {

                if (propertyGridObjs.SelectedGridItem.PropertyDescriptor.Attributes.Contains(new DecNumberAttribute()))
                {

                    e.SuppressKeyPress = true;
                    if (KeysCheck.KeyIsNum(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Control)
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Alt || e.Shift || e.KeyCode == Keys.Alt)
                    {
                        e.SuppressKeyPress = true;
                    }
                    if (KeysCheck.KeyIsEssential(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }

                }

                if (propertyGridObjs.SelectedGridItem.PropertyDescriptor.Attributes.Contains(new DecNegativeNumberAttribute()))
                {

                    e.SuppressKeyPress = true;
                    if (KeysCheck.KeyIsNum(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (KeysCheck.KeyIsMinus(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Control)
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Alt || e.Shift || e.KeyCode == Keys.Alt)
                    {
                        e.SuppressKeyPress = true;
                    }
                    if (KeysCheck.KeyIsEssential(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }

                }

                if (propertyGridObjs.SelectedGridItem.PropertyDescriptor.Attributes.Contains(new HexNumberAttribute()))
                {

                    e.SuppressKeyPress = true;
                    if (KeysCheck.KeyIsNum(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Shift)
                    {
                        e.SuppressKeyPress = true;
                    }
                    if (KeysCheck.KeyIsHex(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Control)
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Alt || e.KeyCode == Keys.Alt)
                    {
                        e.SuppressKeyPress = true;
                    }
                    if (KeysCheck.KeyIsEssential(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }

                }

                if (propertyGridObjs.SelectedGridItem.PropertyDescriptor.Attributes.Contains(new FloatNumberAttribute()))
                {

                    e.SuppressKeyPress = true;
                    if (KeysCheck.KeyIsNum(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (KeysCheck.KeyIsMinus(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (KeysCheck.KeyIsCommaDot(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (KeysCheck.KeyIsOnlyDot(e.KeyValue))
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Control)
                    {
                        e.SuppressKeyPress = false;
                    }
                    if (e.Alt || e.Shift || e.KeyCode == Keys.Alt)
                    {
                        e.SuppressKeyPress = true;
                    }
                    if (KeysCheck.KeyIsEssential(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                }

                if (propertyGridObjs.SelectedGridItem.PropertyDescriptor.Attributes.Contains(new NoKeyAttribute()))
                {
                    e.SuppressKeyPress = true;
                    if (KeysCheck.KeyIsEssentialNoKey(e.KeyCode))
                    {
                        e.SuppressKeyPress = false;
                    }
                }
            }

            #endregion
        }

        private void MainForm_KeyUp(object sender, KeyEventArgs e)
        {
            cameraMove.isControlDown = e.Control;
        }

        /// <summary>
        /// Shows or hides the floating Performance Monitor overlay (FPS/CPU/RAM), positioning it
        /// in the top-right corner of the GL view the first time it's shown. The user can then
        /// drag it anywhere; its position is intentionally not persisted between sessions.
        /// </summary>
        public void SetPerformanceMonitorVisible(bool visible)
        {
            if (visible)
            {
                if (performanceTracker == null)
                {
                    performanceTracker = new Re4QuadExtremeEditor.src.Controls.PerformanceLabelTracker(toolStripLabelPerformance);
                }
                performanceTracker.Start();
            }
            else
            {
                performanceTracker?.Stop();
            }
        }

        /// <summary>
        /// Applies the "Hide Move Camera Page" option to the currently-open CameraMoveControl.
        /// Called right after the Options dialog saves Globals.HideMoveCameraPage, so the
        /// pads show/hide immediately without needing a restart.
        /// </summary>
        public void ApplyHideMoveCameraPage()
        {
            cameraMove?.ApplyHideMoveCameraPage();
        }

        /// <summary>
        /// Applies the current Dark/Light mode to the property search bar and the performance
        /// label. Neither is caught cleanly by the generic DarkMode.Apply() walk (one has an
        /// internal drawn button, the other needs a theme-appropriate accent color instead of
        /// plain text color), so both are refreshed explicitly whenever the theme changes.
        /// </summary>
        public void ApplyPropertySearchBarTheme()
        {
            propertySearchBar?.ApplyTheme();
            treeViewObjs.SelectedNodeBackColor = DarkMode.AccentColor;
            propertyGridObjs.SelectedItemWithFocusBackColor = DarkMode.AccentColor;
            if (editStatusStrip != null) editStatusStrip.BackColor = Globals.DarkMode ? DarkMode.ButtonBack : SystemColors.Control;
            UpdateCamButtons(true); // their lit color

            toolStripLabelPerformance.ForeColor = Globals.DarkMode
                ? DarkMode.AccentText
                : Color.FromArgb(0, 120, 0);
            toolStripLabelSaveStatus.ForeColor = Globals.DarkMode ? Color.FromArgb(80, 220, 80) : Color.FromArgb(0, 130, 0);
        }

        /// <summary>
        /// Tracks which panel side's layout is currently applied to splitContainer1,
        /// independent of Globals.PanelSide - lets ApplyPanelSideLayout tell whether a rebuild
        /// is actually needed instead of assuming the panels still match whatever
        /// Globals.PanelSide says.
        /// </summary>
        private PanelSide? appliedLayoutSide = null;

        /// <summary>
        /// Called by OptionsForm after the language changed and the user chose "rebuild the interface".
        /// Closes this form normally (so any unsaved-changes prompt still shows); Program.Main then starts
        /// a fresh instance that builds every control with the new language/fonts. If the close is
        /// cancelled, the restart request is dropped.
        /// </summary>
        public void RestartApplicationForLanguageChange()
        {
            Re4QuadExtremeEditor.Program.RestartAfterExit = true;
            Close();
            if (!IsDisposed)
            {
                Re4QuadExtremeEditor.Program.RestartAfterExit = false;
            }
        }

        /// <summary>
        /// Rebuilds the UI to reflect the current Globals.PanelSide. This is the "soft restart"
        /// the Options dialog offers instead of literally relaunching the process: it's called
        /// right after Globals.PanelSide/BackupConfigs.PanelSide are updated and the config file
        /// is saved.
        /// </summary>
        public void RebuildUIForMode()
        {
            ApplyPanelSideLayout();
        }

        /// <summary>
        /// Swaps which side of splitContainer1 holds the Tree/PropertyGrid group
        /// (splitContainer2) vs. the 3D view (panelGL/panelControls):
        /// - Left (default): Tree/PropertyGrid on the left, 3D view on the right.
        /// - Right: Tree/PropertyGrid on the right, 3D view on the left.
        /// Safe to call multiple times (e.g. once from the constructor, again whenever the
        /// setting changes) - it tracks the side it last applied (appliedLayoutSide) and
        /// no-ops if Globals.PanelSide hasn't actually changed since, and otherwise always
        /// resolves both panels' contents from scratch, so it can't get out of sync with
        /// Globals.PanelSide.
        /// </summary>
        private void ApplyPanelSideLayout()
        {
            if (appliedLayoutSide == Globals.PanelSide)
            {
                return;
            }

            splitContainer1.Panel1.SuspendLayout();
            splitContainer1.Panel2.SuspendLayout();
            splitContainer1.FixedPanel = FixedPanel.None; // while the sides change
            splitContainer1.Panel1MinSize = splitContainer1.Panel2MinSize = 150;
            float treePart = splitContainer2.Height > 0 ? splitContainer2.SplitterDistance / (float)splitContainer2.Height : 0f;

            splitContainer1.Panel1.Controls.Clear();
            splitContainer1.Panel2.Controls.Clear();

            // Tree/PropertyGrid group always keeps the same on-screen width; only which side
            // it's cut from changes. Re4Quad Mode cuts it from the left (SplitterDistance is
            // measured from Panel1's edge), so Blender Mode must cut the identical width from
            // the right instead - i.e. mirror it across splitContainer1's total width - rather
            // than reusing whatever the previous SplitterDistance happened to be, which is what
            // caused the 3D view to end up covering the Tree/PropertyGrid group after a swap.
            int treeGroupWidth = TreePanelWidth();
            int totalWidth = splitContainer1.Width - splitContainer1.SplitterWidth;
            if (totalWidth <= 0)
            {
                totalWidth = splitContainer1.Panel1MinSize + splitContainer1.Panel2MinSize + treeGroupWidth;
            }

            if (Globals.PanelSide == PanelSide.Right)
            {
                // 3D view on the left, Tree/PropertyGrid on the right.
                splitContainer1.Panel1.Controls.Add(panelGL);
                splitContainer1.Panel1.Controls.Add(panelControls);
                splitContainer1.Panel2.Controls.Add(splitContainer2);

                splitContainer1.SplitterDistance = Math.Max(
                    splitContainer1.Panel1MinSize,
                    Math.Min(totalWidth - splitContainer1.Panel2MinSize, totalWidth - treeGroupWidth));
            }
            else
            {
                // Left (default): Tree/PropertyGrid on the left, 3D view on the right.
                splitContainer1.Panel1.Controls.Add(splitContainer2);
                splitContainer1.Panel2.Controls.Add(panelGL);
                splitContainer1.Panel2.Controls.Add(panelControls);

                splitContainer1.SplitterDistance = Math.Max(
                    splitContainer1.Panel1MinSize,
                    Math.Min(totalWidth - splitContainer1.Panel2MinSize, treeGroupWidth));
            }

            splitContainer1.Panel1.ResumeLayout(true);
            splitContainer1.Panel2.ResumeLayout(true);

            // panelGL/panelControls use Anchor (not Dock) sized/positioned for the Panel2 they
            // were originally designed in. Anchor only maintains distances from the point a
            // control is added to its container - reparenting via Controls.Add() does NOT
            // recompute that baseline against the new parent's size, so without this they'd
            // keep whatever Location/Size they had in their old parent and end up misplaced
            // (this was the exact cause of the 3D view appearing to cover the Tree/PropertyGrid
            // group after a mode swap: panelGL kept Panel2's old width instead of matching
            // whichever panel it just moved into). Re-anchoring them here to fill their current
            // parent, top-to-bottom, reproduces the original layout regardless of which side
            // they're now hosted on.
            Control glHost = panelGL.Parent;
            if (glHost != null)
            {
                const int gap = 4; // matches the original Designer spacing between panelGL and panelControls

                panelControls.Location = new Point(0, Math.Max(0, glHost.ClientSize.Height - panelControls.Height));
                panelControls.Size = new Size(glHost.ClientSize.Width, panelControls.Height);

                panelGL.Location = new Point(0, 0);
                panelGL.Size = new Size(glHost.ClientSize.Width, Math.Max(0, panelControls.Location.Y - gap));
            }
            // measured now: the anchors moved it while the panels changed their size
            cameraMove.Left = panelControls.ClientSize.Width - cameraMove.Width;
            LayoutCamButtons();

            // Force an immediate full repaint: SuspendLayout/ResumeLayout alone doesn't
            // guarantee the old Panel1/Panel2 contents get erased before the new ones draw, so
            // without this the previous arrangement's leftover pixels can stay visible
            // underneath the new one until some unrelated repaint happens to clear them.
            splitContainer1.PerformLayout();
            splitContainer1.Panel1.Invalidate(true);
            splitContainer1.Panel2.Invalidate(true);
            splitContainer1.Invalidate(true);
            splitContainer1.Refresh();

            // the same part of the height for the tree on both sides
            if (treePart > 0f)
                splitContainer2.SplitterDistance = Math.Max(splitContainer2.Panel1MinSize,
                    Math.Min(splitContainer2.Height - splitContainer2.Panel2MinSize - splitContainer2.SplitterWidth, (int)Math.Round(treePart * splitContainer2.Height)));

            appliedLayoutSide = Globals.PanelSide;
        }

        /// <summary>
        /// The window gets its real size after the layout was made (maximized, and later on Wine). The splitter grew with it, so the
        /// saved width became more than half of the screen.
        /// </summary>
        private void KeepTreePanelWidth()
        {
            int total = splitContainer1.Width - splitContainer1.SplitterWidth;
            if (appliedLayoutSide == null || WindowState == FormWindowState.Minimized || total < splitContainer1.Panel1MinSize + splitContainer1.Panel2MinSize) return;
            int width = TreePanelWidth();
            int distance = appliedLayoutSide == PanelSide.Right ? total - width : width;
            distance = Math.Max(splitContainer1.Panel1MinSize, Math.Min(total - splitContainer1.Panel2MinSize, distance));
            if (distance != splitContainer1.SplitterDistance) splitContainer1.SplitterDistance = distance;
        }

        /// <summary>Width of the tree and the properties: the one the user dragged, on both sides, or the usual part of the window.</summary>
        private int TreePanelWidth()
        {
            int total = splitContainer1.Width - splitContainer1.SplitterWidth;
            int wanted = Globals.BackupConfigs?.TreePanelWidth ?? 0;
            if (wanted <= 0) wanted = Math.Max(208, Math.Min(420, (int)(total * 208L / 892)));
            return Math.Max(150, Math.Min(wanted, Math.Max(150, total - 300)));
        }

        private void RememberTreePanelWidth()
        {
            if (Globals.BackupConfigs == null) return;
            int width = splitContainer2.Width;
            if (width < 150 || width == Globals.BackupConfigs.TreePanelWidth) return;
            Globals.BackupConfigs.TreePanelWidth = width;
            try { Re4QuadExtremeEditor.src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs); } catch (Exception) { }
        }

        private string GetLastDirectoryForType(string fileType)
        {
            switch (fileType)
            {
                case "ESL": return Globals.LastDirectoryESL;
                case "ETS": return Globals.LastDirectoryETS;
                case "ITA": return Globals.LastDirectoryITA;
                case "AEV": return Globals.LastDirectoryAEV;
                case "DSE": return Globals.LastDirectoryDSE;
                case "FSE": return Globals.LastDirectoryFSE;
                case "SAR": return Globals.LastDirectorySAR;
                case "EAR": return Globals.LastDirectoryEAR;
                case "EMI": return Globals.LastDirectoryEMI;
                case "AVL": return Globals.LastDirectoryAVL;
                case "SMX": return Globals.LastDirectorySMX;
                case "CAM": return Globals.LastDirectoryCAM;
                case "RTP": return Globals.LastDirectoryRTP;
                case "ESE": return Globals.LastDirectoryESE;
                case "LIT": return Globals.LastDirectoryLIT;
                case "EFF": return Globals.LastDirectoryEFFBLOB;
                default: return Globals.LastDirectory;
            }
        }

        private void SetLastDirectoryForType(string fileType, string directory)
        {
            switch (fileType)
            {
                case "ESL": Globals.LastDirectoryESL = directory; Globals.BackupConfigs.LastDirectoryESL = directory; break;
                case "ETS": Globals.LastDirectoryETS = directory; Globals.BackupConfigs.LastDirectoryETS = directory; break;
                case "ITA": Globals.LastDirectoryITA = directory; Globals.BackupConfigs.LastDirectoryITA = directory; break;
                case "AEV": Globals.LastDirectoryAEV = directory; Globals.BackupConfigs.LastDirectoryAEV = directory; break;
                case "DSE": Globals.LastDirectoryDSE = directory; Globals.BackupConfigs.LastDirectoryDSE = directory; break;
                case "FSE": Globals.LastDirectoryFSE = directory; Globals.BackupConfigs.LastDirectoryFSE = directory; break;
                case "SAR": Globals.LastDirectorySAR = directory; Globals.BackupConfigs.LastDirectorySAR = directory; break;
                case "EAR": Globals.LastDirectoryEAR = directory; Globals.BackupConfigs.LastDirectoryEAR = directory; break;
                case "EMI": Globals.LastDirectoryEMI = directory; Globals.BackupConfigs.LastDirectoryEMI = directory; break;
                case "AVL": Globals.LastDirectoryAVL = directory; Globals.BackupConfigs.LastDirectoryAVL = directory; break;
                case "SMX": Globals.LastDirectorySMX = directory; Globals.BackupConfigs.LastDirectorySMX = directory; break;
                case "CAM": Globals.LastDirectoryCAM = directory; Globals.BackupConfigs.LastDirectoryCAM = directory; break;
                case "RTP": Globals.LastDirectoryRTP = directory; Globals.BackupConfigs.LastDirectoryRTP = directory; break;
                case "ESE": Globals.LastDirectoryESE = directory; Globals.BackupConfigs.LastDirectoryESE = directory; break;
                case "LIT": Globals.LastDirectoryLIT = directory; Globals.BackupConfigs.LastDirectoryLIT = directory; break;
                case "EFF": Globals.LastDirectoryEFFBLOB = directory; Globals.BackupConfigs.LastDirectoryEFFBLOB = directory; break;
                default: Globals.LastDirectory = directory; Globals.BackupConfigs.LastDirectory = directory; break;
            }
        }

        private void SetInitialDirectory(System.Windows.Forms.FileDialog dialog, string fileType = null)
        {
            if (dialog is OpenFileDialog) dialog.FileName = null;
            string dir = GetLastDirectoryForType(fileType);
            if (!string.IsNullOrEmpty(dir) && System.IO.Directory.Exists(dir))
                dialog.InitialDirectory = dir;
        }

        private void SaveLastDirectory(string filePath, string fileType = null)
        {
            if (!string.IsNullOrEmpty(filePath))
            {
                string directory = System.IO.Path.GetDirectoryName(filePath);
                SetLastDirectoryForType(fileType, directory);
                try { Re4QuadExtremeEditor.src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs); } catch { }
            }
        }

        #endregion

    }
}
