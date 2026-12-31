using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.JSON;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    public partial class SelectRoomForm : Form
    {
        /// <summary>
        /// evendo que acontece depois de clicar em load;
        /// </summary>
        public event EventHandler onLoadButtonClick;
        internal Func<bool> AllowRoomLoad { get; set; }
        internal bool RoomLoaded { get; private set; }

        private static readonly LoadRoomDllVersion[] FileSources =
        {
            LoadRoomDllVersion.WithoutAnyDLL, LoadRoomDllVersion.SideLoadPlayer7z,
            LoadRoomDllVersion.Qingsheng, LoadRoomDllVersion.Raz0r
        };

        private static readonly RoomModelLoadSource[] ModelSources =
        {
            RoomModelLoadSource.None, RoomModelLoadSource.Xcar, RoomModelLoadSource.Smd,
            RoomModelLoadSource.Smd0000, RoomModelLoadSource.SmdSideLoadPlayer7z,
            RoomModelLoadSource.SmdData, RoomModelLoadSource.SmdStageRaz0r
        };

        public LoadRoomDllVersion SelectedDllVersion => comboBoxSelectVersion.SelectedIndex < 0
            ? LoadRoomDllVersion.Qingsheng : FileSources[comboBoxSelectVersion.SelectedIndex];

        public RoomModelLoadSource SelectedModelSource => comboBoxModelSource.SelectedIndex < 0
            ? RoomModelLoadSource.Xcar : ModelSources[comboBoxModelSource.SelectedIndex];

        /// <summary>
        /// The list of file extensions (no dot, e.g. "AEV", "ITA") the user checked in "Load Files".
        /// </summary>
        public List<string> SelectedFileTypesToLoad { get; private set; } = new List<string>();

        public SelectRoomForm()
        {
            InitializeComponent();

            KeyPreview = true;
            textBoxGamePath.Text = Globals.DirectoryUHDRE4;
            if (Globals.BackupConfigs?.ShowGamePathInSelectRoom != true)
            {
                int row = textBoxGamePath.Top - buttonLoad.Top;
                labelGamePath.Visible = textBoxGamePath.Visible = buttonGamePath.Visible = false;
                MinimumSize = new Size(MinimumSize.Width, MinimumSize.Height - row);
                MaximumSize = new Size(MaximumSize.Width, MaximumSize.Height - row);
                Height -= row;
            }
            comboBoxRoomList.Items.Add(Lang.GetText(eLang.NoneRoom));
            comboBoxRoomList.SelectedIndex = 0;
            comboBoxRoomList.Items.AddRange(DataBase.RoomList.ToArray());
            if (DataBase.SelectedRoom != null)
            {
                if (comboBoxRoomList.Items.Contains(DataBase.SelectedRoom.GetRoomInfo))
                {
                    comboBoxRoomList.SelectedIndex = comboBoxRoomList.Items.IndexOf(DataBase.SelectedRoom.GetRoomInfo);
                }
            }

            comboBoxSelectVersion.Items.Clear();
            comboBoxSelectVersion.Items.AddRange(new[]
            {
                Lang.T(@"Load from BIO4\STX"),
                Lang.T(@"Load from BIO4\SideLoad\Room\rXXX\ - Player7z"),
                Lang.T(@"Load from BIO4\Data\rXXX\ - Qingsheng"),
                Lang.T(@"Load from FILES\STAGE\rXXX\ - Raz0r")
            });
            comboBoxSelectVersion.SelectedIndex = Array.IndexOf(FileSources, Globals.LastSelectedDllVersion);

            comboBoxModelSource.Items.Clear();
            comboBoxModelSource.Items.AddRange(new[]
            {
                Lang.T("None [Don't load any model]"),
                Lang.T("Load from Xscar [Normal if you don't edit Smd]"),
                Lang.T(@"Load from BIO4\STX - rXXX_XX.SMD"),
                Lang.T(@"Load from BIO4\STX - 0000.SMD"),
                Lang.T(@"Load from BIO4\SideLoad\Room\rXXX\ - Player7z"),
                Lang.T(@"Load from BIO4\Data\rXXX\ - Qingsheng"),
                Lang.T(@"Load from FILES\STAGE\rXXX\ - Raz0r")
            });
            comboBoxModelSource.SelectedIndex = Array.IndexOf(ModelSources, Globals.LastSelectedModelSource);

            comboBoxRoomList.KeyPress += comboBoxRoomList_KeyPress;

            {
                ToolStripMenuItem osd = new ToolStripMenuItem
                {
                    CheckOnClick = true,
                    Name = "toolStripMenuItemLoadOSD",
                    Tag = "OSD",
                    Text = string.Format(Lang.GetText(eLang.SelectRoomFileTypeFormat), "OSD")
                };
                osd.Click += toolStripMenuItemLoadFileType_Click;
                int atOsd = contextMenuStripLoadFiles.Items.IndexOf(toolStripMenuItemLoadBLK);
                contextMenuStripLoadFiles.Items.Insert(atOsd >= 0 ? atOsd + 1 : contextMenuStripLoadFiles.Items.Count, osd);
            }

            foreach (string colExt in new string[] { "SAT", "EAT", "ANM", "MDT" })
            {
                if (SldPreview.IsHiddenType(colExt)) continue;
                ToolStripMenuItem col = new ToolStripMenuItem
                {
                    CheckOnClick = true,
                    Name = "toolStripMenuItemLoad" + colExt,
                    Tag = colExt,
                    Text = string.Format(Lang.GetText(eLang.SelectRoomFileTypeFormat), colExt)
                };
                col.Click += toolStripMenuItemLoadFileType_Click;
                int atCol = contextMenuStripLoadFiles.Items.IndexOf(toolStripMenuItemLoadBLK);
                contextMenuStripLoadFiles.Items.Insert(atCol >= 0 ? atCol + 1 : contextMenuStripLoadFiles.Items.Count, col);
            }

            if (SldPreview.Unlocked)
            {
                // hidden feature: "Sliding System" files in the Load Files list (right after BLK)
                ToolStripMenuItem sld = new ToolStripMenuItem
                {
                    CheckOnClick = true,
                    Name = "toolStripMenuItemLoadSLD",
                    Tag = "SLD",
                    Text = string.Format(Lang.GetText(eLang.SelectRoomFileTypeFormat), "SLD")
                };
                sld.Click += toolStripMenuItemLoadFileType_Click;
                int at = contextMenuStripLoadFiles.Items.IndexOf(toolStripMenuItemLoadBLK);
                contextMenuStripLoadFiles.Items.Insert(at >= 0 ? at + 1 : contextMenuStripLoadFiles.Items.Count, sld);
            }

            Class.MenuOrder.Register(Class.MenuOrder.Load, contextMenuStripLoadFiles.Items);

            loadAllFiles = new ToolStripMenuItem { Name = "toolStripMenuItemSelectAllFiles", Text = Lang.T("Select all of them") };
            loadAllFiles.Click += (s, e) =>
            {
                bool all = !loadAllFiles.Checked; // a second click clears them
                foreach (ToolStripMenuItem item in FileTypeItems()) item.Checked = all;
                UpdateLoadFilesButtonText();
            };
            contextMenuStripLoadFiles.Items.Add(new ToolStripSeparator());
            contextMenuStripLoadFiles.Items.Add(loadAllFiles);

            if (Globals.BackupConfigs?.RememberLoadFiles == true && Globals.BackupConfigs.RoomFileTypesToLoad is List<string> rememberedFileTypes)
            {
                var checkedTypes = new HashSet<string>(rememberedFileTypes, StringComparer.OrdinalIgnoreCase);
                foreach (var item in FileTypeItems())
                    item.Checked = checkedTypes.Contains((string)item.Tag);
            }

            UpdateLoadFilesButtonText();

            if (Lang.LoadedTranslation)
            {
                StartUpdateTranslation();
            }

            if (Globals.DarkMode)
            {
                DarkMode.Apply(this);
            }
            else
            {
                DarkMode.ApplyLight(this);
            }

            // contextMenuStripLoadFiles (the "Load files" dropdown) is shown manually via
            // .Show(...) and is never part of this Form's Controls collection, so the
            // Apply/ApplyLight walk above never reaches it - color it explicitly here.
            DarkMode.ApplyToContextMenuStrip(contextMenuStripLoadFiles, Globals.DarkMode);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            EnsureRoomComboOpensDownward();
        }

        /// <summary>
        /// A ComboBox's drop-down opens upward whenever the list would not fit between the
        /// combo and the bottom of the screen. This dialog is centered over the main window, so on
        /// small/scaled screens (Winlator) the room list didn't fit below and flipped upward.
        /// If it would not fit, move the dialog up just enough so the list opens downward.
        /// </summary>
        private void EnsureRoomComboOpensDownward()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int listHeight = comboBoxRoomList.DropDownHeight + 8;
            Point comboBottom = comboBoxRoomList.PointToScreen(new Point(0, comboBoxRoomList.Height));
            int overflow = comboBottom.Y + listHeight - area.Bottom;
            if (overflow > 0)
            {
                Top = Math.Max(area.Top, Top - overflow);
            }
        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void buttonLoadFiles_Click(object sender, EventArgs e)
        {
            contextMenuStripLoadFiles.Show(buttonLoadFiles, new Point(0, buttonLoadFiles.Height));
        }

        private void toolStripMenuItemLoadFileType_Click(object sender, EventArgs e)
        {
            // CheckOnClick already toggled Checked; just refresh the button label.
            UpdateLoadFilesButtonText();
        }

        private void contextMenuStripLoadFiles_Closing(object sender, ToolStripDropDownClosingEventArgs e)
        {
            // keep the checklist open when the user is just clicking items
            if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked)
            {
                e.Cancel = true;
            }
        }

        private ToolStripMenuItem loadAllFiles;

        /// <summary>The file types of the list, without "Select all of them".</summary>
        private IEnumerable<ToolStripMenuItem> FileTypeItems() { return contextMenuStripLoadFiles.Items.OfType<ToolStripMenuItem>().Where(i => i != loadAllFiles); }

        private void UpdateLoadFilesButtonText()
        {
            int count = FileTypeItems().Count(i => i.Checked);
            loadAllFiles.Checked = FileTypeItems().All(i => i.Checked);
            buttonLoadFiles.Text = string.Format(Lang.GetText(eLang.buttonLoadFilesText), count);
        }

        // accumulates keystrokes typed in quick succession for type-ahead search in comboBoxRoomList (e.g. typing "R108")
        private string _roomListSearchBuffer = "";
        private DateTime _roomListSearchLastKeyTime = DateTime.MinValue;
        private static readonly TimeSpan RoomListSearchResetDelay = TimeSpan.FromSeconds(1);

        private void comboBoxRoomList_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar)) { return; }

            DateTime now = DateTime.Now;
            if (now - _roomListSearchLastKeyTime > RoomListSearchResetDelay)
            {
                _roomListSearchBuffer = "";
            }
            _roomListSearchLastKeyTime = now;
            _roomListSearchBuffer += e.KeyChar;

            // First pass: match from the start of the room name (e.g. typing "R1" matches
            // "R103"). Second pass (fallback): match anywhere in the name, so typing just "103"
            // still finds "R103" even without the "R" prefix, picking the first/topmost match.
            int matchIndex = -1;
            for (int i = 0; i < comboBoxRoomList.Items.Count; i++)
            {
                string itemText = comboBoxRoomList.Items[i].ToString();
                if (itemText.StartsWith(_roomListSearchBuffer, StringComparison.OrdinalIgnoreCase))
                {
                    matchIndex = i;
                    break;
                }
            }

            if (matchIndex == -1)
            {
                for (int i = 0; i < comboBoxRoomList.Items.Count; i++)
                {
                    string itemText = comboBoxRoomList.Items[i].ToString();
                    if (itemText.IndexOf(_roomListSearchBuffer, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matchIndex = i;
                        break;
                    }
                }
            }

            if (matchIndex != -1)
            {
                comboBoxRoomList.SelectedIndex = matchIndex;
            }

            e.Handled = true;
        }

        private void buttonGamePath_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog
            {
                Description = Lang.T("Select the RE4 UHD game folder"),
                SelectedPath = textBoxGamePath.Text.Trim(),
                ShowNewFolderButton = false
            })
                if (dialog.ShowDialog(this) == DialogResult.OK) textBoxGamePath.Text = dialog.SelectedPath;
        }

        private string ResolveGamePath()
        {
            string path = textBoxGamePath.Text.Trim().Trim('"');
            if (string.IsNullOrEmpty(path)) return "";
            if (!Directory.Exists(path)) return null;
            return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
        }

        private void buttonLoad_Click(object sender, EventArgs e)
        {
            string gamePath = ResolveGamePath();
            if (gamePath == null)
            {
                MessageBox.Show(Lang.T("The game folder does not exist."), Lang.T("Game path"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxGamePath.Focus();
                return;
            }

            if (AllowRoomLoad?.Invoke() == false) return;
            bool pathChanged = !string.Equals(gamePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), (Globals.DirectoryUHDRE4 ?? "").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
            Globals.DirectoryUHDRE4 = gamePath;
            buttonLoad.Enabled = false;
            buttonCancel.Enabled = false;

            Globals.LastSelectedDllVersion = SelectedDllVersion;
            Globals.LastSelectedModelSource = SelectedModelSource;

            SelectedFileTypesToLoad = FileTypeItems()
                .Where(i => i.Checked)
                .Select(i => (string)i.Tag) // never the text: it is translated
                .ToList();

            // Both ClearGL() below and the new Room(...) constructor (which loads its
            // models) touch OpenGL state, so this stays on this UI/GL thread rather than
            // a background one. LoadingForm itself runs on its own separate thread (see
            // LoadingForm's remarks), so nothing here needs to pump/yield.
            LoadingForm.RunWithLoading(Lang.GetText(eLang.buttonLoad), setStatus =>
            {
                // remove a antiga: instead of always destroying its GL buffers, hand it
                // to RoomCache so switching back to it later can skip the full re-parse/
                // re-upload - RoomCache.Put only actually calls ClearGL() once the
                // cache's LRU limit is exceeded (see RoomCache's class remarks).
                if (pathChanged)
                {
                    RoomCache.ClearAll();
                    DataBase.SelectedRoom?.ClearGL();
                    DataBase.SelectedRoom = null;
                }
                if (DataBase.SelectedRoom != null)
                {
                    setStatus(Lang.T("Caching current room..."));
                    RoomCache.Put(DataBase.SelectedRoom.GetRoomInfo.RoomKey, DataBase.SelectedRoom.ModelSource, DataBase.SelectedRoom);
                    DataBase.SelectedRoom = null;
                }

                // cria uma nova (ou reusa do cache, se a mesma room+fonte já foi carregada
                // nesta sessão)
                if (comboBoxRoomList.SelectedItem is RoomInfo selectedRoomInfo)
                {
                    Room cached = RoomCache.TryGet(selectedRoomInfo.RoomKey, SelectedModelSource);
                    if (cached != null && cached.SourceFilesChanged())
                    {
                        RoomCache.Invalidate(selectedRoomInfo.RoomKey, SelectedModelSource);
                        cached = null;
                    }

                    if (cached != null)
                    {
                        setStatus(Lang.T("Loading room (cached)..."));
                        DataBase.SelectedRoom = cached;
                    }
                    else
                    {
                        setStatus(Lang.T("Loading room..."));
                        DataBase.SelectedRoom = new Room(selectedRoomInfo, SelectedModelSource);
                    }
                }
                GC.Collect();
            });

            if (Globals.BackupConfigs != null)
            {
                Globals.BackupConfigs.DirectoryUHDRE4 = gamePath;
                Globals.BackupConfigs.RoomFileTypesToLoad = SelectedFileTypesToLoad;
                ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs);
            }

            RoomLoaded = true;
            onLoadButtonClick?.Invoke(comboBoxRoomList.SelectedItem, new EventArgs());
            Close();
        }

        private void SelectRoomForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        }

        private void StartUpdateTranslation() 
        {
            this.Text = Lang.GetText(eLang.SelectRoomForm);
            labelInfo.Text = Lang.GetText(eLang.labelInfo);
            buttonLoad.Text = Lang.GetText(eLang.buttonLoad);
            buttonCancel.Text = Lang.GetText(eLang.buttonCancel2);
        }

    }
}
