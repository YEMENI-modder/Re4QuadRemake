using System;
using System.Drawing;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Controls
{
    /// <summary>With the option "Choose the files of Save All", a mark in the check column means: Save All leaves this file out.</summary>
    public class SaveAllExcludeMenuItem : ToolStripMenuItem
    {
        private bool boxPressed;

        public bool CanSave { get; set; }

        /// <summary>Sets CanSave of the save commands. The menu does it when it opens, a shortcut can come before that.</summary>
        internal static Action Refresh;

        /// <summary>Off: no check boxes, and Save All saves every file.</summary>
        internal static bool Choosing { get { return Globals.BackupConfigs?.ChooseSaveAllFiles == true; } }

        public bool IncludedInSaveAll
        {
            get
            {
                if (!Choosing) return true;
                var files = Globals.BackupConfigs.CtrlSaveFiles;
                return files == null || !files.TryGetValue(Name, out bool included) || included;
            }
            set
            {
                var configs = Globals.BackupConfigs;
                if (configs == null || string.IsNullOrEmpty(Name)) return;
                configs.CtrlSaveFiles[Name] = value;
                JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, configs);
                RefreshCheckbox();
            }
        }

        public SaveAllExcludeMenuItem()
        {
            CheckOnClick = false;
        }

        internal void RefreshCheckbox()
        {
            Checked = !IncludedInSaveAll;
            ToolTipText = Choosing ? Lang.T("Click the check box: a marked file type is NOT saved by Save All (Ctrl+S).") : null;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            boxPressed = Choosing && e.Button == MouseButtons.Left && InCheckboxColumn(e.Location);
            base.OnMouseDown(e);
        }

        private bool InCheckboxColumn(Point point)
        {
            return Owner is ToolStripDropDownMenu menu && menu.ShowCheckMargin &&
                point.X >= 0 && point.X < menu.ImageScalingSize.Width + 10;
        }

        protected override void OnClick(EventArgs e)
        {
            if (boxPressed)
            {
                boxPressed = false;
                IncludedInSaveAll = !IncludedInSaveAll;
                return;
            }
            Refresh?.Invoke();
            if (CanSave) base.OnClick(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            boxPressed = false;
            base.OnMouseLeave(e);
        }
    }
}
