using System;
using System.Linq;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Controls
{
    /// <summary>
    /// Dedicated "Gizmo bar": one row, sitting on top of panelControls (above the Move/Camera
    /// pads), holding only these two selectors:
    ///
    ///     Gizmo Mode : [VIEW / MOVE / Rotation / Scale]  |  Transform Orientation : [Local / Global]
    ///
    /// The orientation half is only meaningful while a gizmo tool (Move/Rotation/Scale) is
    /// active, so MainForm.SetBlenderTool shows/hides it through SetOrientationVisible - the
    /// row's FlowLayoutPanel collapses the hidden items, nothing to re-position by hand.
    ///
    /// History: this control replaced Advertising1Control + Advertising2Control (2026-10),
    /// two leftover ad-banner controls that were reused to host the Local/Global combo box
    /// with a width-based show/hide switch. It used to be a small 166x100 block placed to the
    /// left of cameraMove, with the Gizmo Mode combo stacked above the orientation combo; it is
    /// now a full-width one-row bar (BarHeight tall) so both selectors are labelled and always
    /// in the same place.
    /// </summary>
    public partial class OrientationControl : UserControl
    {
        /// <summary>Height of the bar; MainForm grows panelControls by exactly this much.</summary>
        public const int BarHeight = 34;

        private readonly ReaLTaiizor.Controls.HopeCheckBox checkBoxAutoSize = new ReaLTaiizor.Controls.HopeCheckBox();

        public OrientationControl()
        {
            InitializeComponent();

            // "Auto Size": gizmo grows with the camera distance. Sits at the end of the bar, shown together with Transform Orientation.
            checkBoxAutoSize.Anchor = AnchorStyles.Left;
            checkBoxAutoSize.Size = new System.Drawing.Size(96, 22);
            checkBoxAutoSize.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold);
            checkBoxAutoSize.Margin = new Padding(10, 0, 0, 0);
            checkBoxAutoSize.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OrientationControlAutoSize);
            checkBoxAutoSize.Checked = true; // matches Gizmo.DistanceScalingEnabled
            flowLayoutPanelBar.Controls.Add(checkBoxAutoSize);
        }

        private FlowLayoutPanel right;

        /// <summary>A button at the right end of the bar, after the ones that are there.</summary>
        public PowerLib.WinForms.Controls.XButton AddRightButton(EventHandler click)
        {
            if (right == null)
            {
                right = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, BackColor = System.Drawing.Color.Transparent, Margin = Padding.Empty, Padding = new Padding(0, 3, 6, 0) };
                Controls.Add(right);
                right.SendToBack(); // docked first, the selectors get the rest
            }
            var button = Re4QuadExtremeEditor.src.Forms.PresetUi.NewButton("", 60, click);
            button.Height = 26;
            button.TabStop = false;
            button.Margin = new Padding(3, 1, 0, 1);
            right.Controls.Add(button);
            return button;
        }

        /// <summary>Width that is left for AddRightButton with everything of the left side shown.</summary>
        public int RoomForButtons
        {
            get { return Width - flowLayoutPanelBar.Left - flowLayoutPanelBar.Controls.Cast<Control>().Sum(c => c.Width + c.Margin.Horizontal) - 12; }
        }

        /// <summary>Gizmo "Auto Size" check box (size follows the camera distance).</summary>
        public ReaLTaiizor.Controls.HopeCheckBox AutoSizeCheckBox => checkBoxAutoSize;

        public ComboBox OrientationComboBox => comboBoxOrientation;

        /// <summary>Gizmo Mode selector (VIEW / MOVE / Rotation / Scale) - index order matches MainForm.SetBlenderTool.</summary>
        public ComboBox GizmoModeComboBox => comboBoxGizmoMode;

        /// <summary>Shows the shortcut next to Move / Rotation / Scale in the Gizmo list, e.g. "MOVE (G)". Keeps the selection and raises no SelectedIndexChanged.</summary>
        public void SetGizmoShortcutHints(string move, string rotation, string scale, EventHandler selectedChanged)
        {
            int selected = comboBoxGizmoMode.SelectedIndex;
            comboBoxGizmoMode.SelectedIndexChanged -= selectedChanged;
            comboBoxGizmoMode.Items[0] = Re4QuadExtremeEditor.src.Lang.T("VIEW");
            comboBoxGizmoMode.Items[1] = Hint(Re4QuadExtremeEditor.src.Lang.T("MOVE"), move);
            comboBoxGizmoMode.Items[2] = Hint(Re4QuadExtremeEditor.src.Lang.T("Rotation"), rotation);
            comboBoxGizmoMode.Items[3] = Hint(Re4QuadExtremeEditor.src.Lang.T("Scale"), scale);
            comboBoxGizmoMode.SelectedIndex = selected;
            comboBoxGizmoMode.SelectedIndexChanged += selectedChanged;
        }

        private static string Hint(string text, string shortcut)
        {
            return string.IsNullOrEmpty(shortcut) ? text : text + " (" + shortcut + ")";
        }

        public Label OrientationTitleLabel => labelOrientationTitle;

        /// <summary>"Gizmo Mode:" caption, exposed so MainForm can refresh it on a live language switch.</summary>
        public Label GizmoModeLabel => labelGizmoMode;

        /// <summary>
        /// Shows/hides the whole "| Transform Orientation : [combo]" half of the bar (separator,
        /// caption and combo) together.
        /// </summary>
        public void SetOrientationVisible(bool visible)
        {
            labelBarSeparator.Visible = visible;
            labelOrientationTitle.Visible = visible;
            comboBoxOrientation.Visible = visible;
            checkBoxAutoSize.Visible = visible;
        }
    }
}
