using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.MyProperty;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src;

namespace Re4QuadExtremeEditor.src.Forms
{
    public partial class AddNewObjForm : Form
    {
        public event Class.CustomDelegates.ActivateMethod OnButtonOk_Click;

        private sealed class AevPreset : GroupTypeObjForListBox
        {
            public byte AevType { get; }
            public AevPreset(byte type, string label) : base(GroupType.AEV, label) { AevType = type; }
        }

        private ComboBox effGroupPicker, effEarPicker;
        private Label effGroupLabel, effEarLabel;
        private int normalHeight, buttonRow;
        private EffectEntryTableID preferredEffTable;
        private ushort? preferredEffGroup;

        private sealed class EffChoice
        {
            public ushort Id { get; }
            private readonly string label;

            public EffChoice(ushort id, string label)
            {
                Id = id;
                this.label = label;
            }

            public override string ToString() => label;
        }

        public List<int> AddedCameraEntries { get; } = new List<int>();

        // Custom mode: when the user clicks "Custom", one object is created immediately (ID
        // stored here) and shown in the embedded PropertyGrid for editing. Clicking OK/ADD then
        // creates the requested Amount as usual and clones this object's edited bytes onto all
        // of them, so every new object matches what was customized instead of all-zero bytes.
        private GroupType? customTemplateType = null;
        private ushort? customTemplateID = null;

        public AddNewObjForm(GroupType? initialType = null, Object3D preferredObject = null)
        {
            InitializeComponent();

            KeyPreview = true;

            // Custom button hidden from the UI: visual-only, buttonCustom_Click and the rest
            // of the Custom-mode logic (customTemplateType/customTemplateID, propertyGridCustom)
            // are untouched.
            buttonCustom.Visible = false;

            this.Load += AddNewObjForm_Load;

            if (DataBase.FileETS != null && DataBase.FileETS.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.ETS, Lang.GetText(eLang.AddNewETS)));
            }
            if (DataBase.FileITA != null && DataBase.FileITA.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.ITA, Lang.GetText(eLang.AddNewITA)));
            }
            if (DataBase.FileAEV != null && DataBase.FileAEV.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.AEV, Lang.GetText(eLang.AddNewAEV)));
                if (DataBase.NodeAEV.PropertyMethods.ReturnRe4Version() == Re4Version.UHD)
                {
                    comboBoxType.Items.Add(new AevPreset(0x02, Lang.T("AEV Type 02 - SFD Movie")));
                    comboBoxType.Items.Add(new AevPreset(0x04, Lang.T("AEV Type 04 - Grouped Enemy Trigger")));
                    comboBoxType.Items.Add(new AevPreset(0x07, Lang.T("AEV Type 07 - Item-Key Lock")));
                    comboBoxType.Items.Add(new AevPreset(0x09, Lang.T("AEV Type 09 - Cinematic Continuity")));
                    comboBoxType.Items.Add(new AevPreset(0x0F, Lang.T("AEV Type 0F - SMD Animation")));
                }
            }
            if (DataBase.FileDSE != null && DataBase.FileDSE.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.DSE, Lang.GetText(eLang.AddNewDSE)));
            }
            if (DataBase.FileFSE != null && DataBase.FileFSE.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.FSE, Lang.GetText(eLang.AddNewFSE)));
            }
            if (DataBase.FileSAR != null && DataBase.FileSAR.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.SAR, Lang.GetText(eLang.AddNewSAR)));
            }
            if (DataBase.FileEAR != null && DataBase.FileEAR.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EAR, Lang.GetText(eLang.AddNewEAR)));
            }
            if (DataBase.FileEMI != null && DataBase.FileEMI.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EMI, Lang.GetText(eLang.AddNewEMI)));
            }
            if (DataBase.FileSHD != null && DataBase.FileSHD.Lines.Count < Consts.AmountLimitSHD)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.SHD, Lang.GetText(eLang.AddNewSHD)));
            }
            if (DataBase.FileSAT != null && DataBase.FileSAT.Lines.Count < Consts.AmountLimitCollision)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.SAT, Lang.GetText(eLang.AddNewSAT)));
            }
            if (DataBase.FileEAT != null && DataBase.FileEAT.Lines.Count < Consts.AmountLimitCollision)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EAT, Lang.GetText(eLang.AddNewEAT)));
            }
            if (DataBase.FileBLK != null)
            {
                if (DataBase.FileBLK.Connect.Count < 32) comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.BLK_CONNECT, Lang.GetText(eLang.AddNewBLKConnect)));
                if (DataBase.FileBLK.AreaInfo.Count < 127) comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.BLK_AREA, Lang.GetText(eLang.AddNewBLKArea)));
                if (DataBase.FileBLK.Volume.Count < Consts.AmountLimitBLKVolume) comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.BLK_VOLUME, Lang.GetText(eLang.AddNewBLKVolume)));
            }
            if (DataBase.FileESE != null && DataBase.FileESE.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.ESE, Lang.GetText(eLang.AddNewESE)));
            }
            if (DataBase.FileLIT != null && DataBase.FileLIT.LightGroups.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.LIT_GROUPS, Lang.GetText(eLang.AddNewLITGroup)));
            }
            if (DataBase.FileLIT != null && DataBase.FileLIT.LightEntrys.Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.LIT_ENTRYS, Lang.GetText(eLang.AddNewLITEntry)));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._TableEffectEntry.EffectEntry.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_EffectEntry_ForAdd_Table7, Lang.T("Add Effect Entry in Table 7 - Effect 0")));
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_EffectEntry_ForAdd_Table8, Lang.T("Add Effect Entry in Table 8 - Effect 1")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table7_Effect0_Group.Table_Effect_Group.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table7_Effect_0, Lang.T("Add Effect Group in Table 7 - Effect 0")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table8_Effect1_Group.Table_Effect_Group.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table8_Effect_1, Lang.T("Add Effect Group in Table 8 - Effect 1")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table9.Table9Lines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table9, Lang.T("Add Path Point in Table 9")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table0.TableLines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table0, Lang.T("Add Entry in Table 0 - TPL Texture Reference")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table1.TableLines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table1, Lang.T("Add Entry in Table 1 - Effect 0 Reference")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table2.TableLines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table2, Lang.T("Add or Edit Entry in Table 2 - EAR")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table3.TableLines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table3, Lang.T("Add Entry in Table 3 - Effect Path Reference")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table4.TableLines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table4, Lang.T("Add Entry in Table 4 - BIN Model Reference")));
            }
            if (DataBase.FileEFF != null && DataBase.FileEFF._Table6.TableLines.Count < 10000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.EFF_Table6, Lang.T("Add Entry in Table 6 - Texture Metadata")));
            }

            // AVL/RTP/CAM: added to the project (File_AVL_Group/File_RTP_Group/File_CAM_Group,
            // TreeNodeObj/ObjMethods/MyProperty wiring, etc.) in earlier sessions but never wired
            // into this "Add New" list - so far the only way to add one was duplicating an
            // existing node. Following the same plain-English-label pattern the EFF table entries
            // above already use (rather than adding new eLang/translation entries for a feature
            // this new). Each type's own AddNewLineID enforces its own Consts.AmountLimit* cap
            // (AVL 5000, CAM/CAM_ZONE 1000, RTP 255) via the same CreateSingleObject/buttonOK_Click
            // path every other type already goes through - this list only decides which options
            // are offered, not how the limit is enforced.
            if (DataBase.FileAVL != null && DataBase.FileAVL.Locks.Count < Consts.AmountLimitAVL)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.AVL, Lang.T("Add New Lock AVL Object")));
            }
            if (DataBase.FileSMX != null && DataBase.FileSMX.Entries.Count < Consts.AmountLimitSMX)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.SMX, Lang.GetText(eLang.AddNewObjSMX)));
            }
            if (DataBase.FileRTP != null && DataBase.FileRTP.Nodes.Count < Consts.AmountLimitRTP)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.RTP, Lang.T("Add New Route Point RTP Object")));
            }
            if (DataBase.FileCAM != null && DataBase.FileCAM.Cameras.Count < Consts.AmountLimitCAM)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.CAM, Lang.T("Add New Camera CAM Object")));
            }
            if (DataBase.FileCAM != null && DataBase.FileCAM.Zones.Count < Consts.AmountLimitCAM && DataBase.FileCAM.Cameras.Count < Consts.AmountLimitCAM)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.CAM_ZONE, Lang.T("Add New Trigger Camera CAM Object")));
            }

            if (DataBase.FileOSD != null && DataBase.FileOSD.Lines.Count < 1000)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.OSD, Lang.T("Add New OSD Object")));
            }
            if (DataBase.FileANM != null && DataBase.FileANM.Lines.Count < File_ANM_Group.MaxRecords)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.ANM, Lang.GetText(eLang.AddNewANM)));
            }
            if (DataBase.FileMDT != null && DataBase.FileMDT.Count < File_MDT_Group.MaxMessages)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.MDT, Lang.T("Add New MDT Message")));
            }
            // a SLD file holds exactly one object, so it is offered only while the file is empty
            if (DataBase.FileSLD != null && DataBase.FileSLD.Lines.Count == 0)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.SLD, Lang.T("Add New SLD Object")));
            }

            if (comboBoxType.Items.Count == 0)
            {
                comboBoxType.Items.Add(new GroupTypeObjForListBox(GroupType.NULL, Lang.GetText(eLang.AddNewNull)));
                comboBoxType.Enabled = false;
                numericUpDownAmount.Enabled = false;
                buttonOK.Enabled = false;
            }
            if (DataBase.FileEFF != null)
            {
                var selected = preferredObject ?? DataBase.SelectedNodes?.Values.OfType<Object3D>().LastOrDefault();
                if (DataBase.FileEFF.TryGetEffectGroup(selected, out preferredEffTable, out ushort order))
                {
                    preferredEffGroup = order;
                    if (!initialType.HasValue)
                        initialType = preferredEffTable == EffectEntryTableID.Table7 ? GroupType.EFF_EffectEntry_ForAdd_Table7 : GroupType.EFF_EffectEntry_ForAdd_Table8;
                }

                InitEffDestination();
            }

            comboBoxType.SelectedItem = comboBoxType.Items.OfType<GroupTypeObjForListBox>().FirstOrDefault(item => item.ID == initialType);
            if (comboBoxType.SelectedIndex < 0) comboBoxType.SelectedIndex = 0;

            if (Lang.LoadedTranslation)
            {
                StartUpdateTranslation();
            }
        }

        private void InitEffDestination()
        {
            normalHeight = ClientSize.Height;
            buttonRow = buttonOK.Top;

            effGroupLabel = new Label { Text = Lang.T("Effect group"), AutoSize = true, Left = 10, Top = buttonRow };
            effGroupPicker = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, Left = 10, Top = buttonRow + 17, Width = 242,
                AutoCompleteSource = AutoCompleteSource.ListItems, AutoCompleteMode = AutoCompleteMode.SuggestAppend
            };
            effEarLabel = new Label { Text = Lang.T("EAR link"), AutoSize = true, Left = 266, Top = buttonRow };
            effEarPicker = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, Left = 266, Top = buttonRow + 17, Width = 376
            };
            effEarPicker.Items.Add(new EffChoice(EarLinks.Everywhere, Lang.T("FFFF - Always active")));
            for (ushort area = 0; area < 32; area++)
                effEarPicker.Items.Add(new EffChoice(area, $"{area:X4} - {EarLinks.AreasOf(area)}"));

            effGroupPicker.SelectedIndexChanged += (sender, args) => SelectEarForEffectGroup();
            Controls.AddRange(new Control[] { effGroupLabel, effGroupPicker, effEarLabel, effEarPicker });
            comboBoxType.SelectedIndexChanged += (sender, args) => UpdateEffDestination();
        }

        private void UpdateEffDestination()
        {
            if (!(comboBoxType.SelectedItem is GroupTypeObjForListBox type)) return;

            bool table7Entry = type.ID == GroupType.EFF_EffectEntry_ForAdd_Table7;
            bool table8Entry = type.ID == GroupType.EFF_EffectEntry_ForAdd_Table8;
            bool earRow = type.ID == GroupType.EFF_Table2;
            bool hasGroup = table7Entry || table8Entry || earRow;
            bool hasEar = earRow || type.ID == GroupType.EFF_Table8_Effect_1;

            effGroupLabel.Visible = effGroupPicker.Visible = hasGroup;
            effEarLabel.Visible = effEarPicker.Visible = hasEar;
            int extra = hasGroup || hasEar ? 48 : 0;
            ClientSize = new Size(ClientSize.Width, normalHeight + extra);
            buttonOK.Top = buttonCancel.Top = buttonCustom.Top = numericUpDownAmount.Top = buttonRow + extra;
            labelAmountInfo.Top = buttonRow + extra + 3;
            numericUpDownAmount.Enabled = !earRow;

            var table = table7Entry ? EffectEntryTableID.Table7 : EffectEntryTableID.Table8;
            effGroupPicker.Items.Clear();
            if (hasGroup)
            {
                var file = DataBase.FileEFF;
                var groups = file._TableEffectGroups[table].Table_Effect_Group.Values.OrderBy(group => group.OrderID);
                foreach (var group in groups)
                {
                    int count = file._TableEffectEntry.GetEntryCountInGroup(group.OrderID, table);
                    string effect = Lang.T(table7Entry ? "Effect 0" : "Effect 1");
                    effGroupPicker.Items.Add(new EffChoice(group.OrderID, $"{effect} / {Lang.T("Group")} {group.OrderID} ({count})"));
                }
                effGroupPicker.SelectedItem = effGroupPicker.Items.OfType<EffChoice>()
                    .FirstOrDefault(choice => preferredEffTable == table && preferredEffGroup == choice.Id);
                if (effGroupPicker.SelectedIndex < 0 && effGroupPicker.Items.Count != 0) effGroupPicker.SelectedIndex = 0;
            }
            SelectEarForEffectGroup();
            buttonOK.Enabled = !hasGroup || effGroupPicker.SelectedIndex >= 0;
        }

        private void SelectEarForEffectGroup()
        {
            var choice = effGroupPicker.SelectedItem as EffChoice;
            if (effEarPicker.Items.Count > 33) effEarPicker.Items.RemoveAt(33);
            if (comboBoxType.SelectedItem is GroupTypeObjForListBox type && type.ID == GroupType.EFF_Table2 && choice != null &&
                DataBase.FileEFF._Table2.FindEarRow(choice.Id) is ushort rowId)
            {
                ushort link = DataBase.FileEFF._Table2.Methods2.ReturnEarLinkID(rowId);
                var existing = effEarPicker.Items.OfType<EffChoice>().FirstOrDefault(item => item.Id == link);
                if (existing == null)
                {
                    existing = new EffChoice(link, $"{link:X4} - {EarLinks.AreasOf(link)}");
                    effEarPicker.Items.Add(existing);
                }
                effEarPicker.SelectedItem = existing;
            }
            else
            {
                effEarPicker.SelectedIndex = 0;
            }
        }

        private void AddNewObjForm_Load(object sender, EventArgs e)
        {
            if (Globals.DarkMode)
            {
                DarkMode.Apply(this);
            }
        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        /// <summary>
        /// SpecialProperty/NewAge_*_Property call updateMethods.UpdateGL() etc. directly
        /// (without a null-check) after every edit, since normally MainForm supplies real
        /// delegates for those. This form has no GL/TreeView of its own, so a no-op UpdateMethods
        /// is supplied instead of null to avoid a NullReferenceException on every property edit.
        /// </summary>
        private Class.ObjMethods.UpdateMethods NoOpUpdateMethods()
        {
            return new Class.ObjMethods.UpdateMethods
            {
                UpdateGL = () => { },
                UpdatePropertyGrid = () => { },
                UpdateTreeViewObjs = () => { },
                UpdateMoveObjSelection = () => { },
                UpdateOrbitCamera = () => { }
            };
        }

        private void buttonCustom_Click(object sender, EventArgs e)
        {
            if (!(comboBoxType.SelectedItem is GroupTypeObjForListBox gt)) return;

            ushort? newID = CreateSingleObject(gt.ID);
            if (newID == null)
            {
                MessageBox.Show(Lang.T("Could not create an object of this type (limit reached or unsupported for Custom)."), "Custom", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            customTemplateType = gt.ID;
            customTemplateID = newID.Value;

            object propertyObject = BuildPropertyObject(gt.ID, newID.Value);
            if (propertyObject == null)
            {
                MessageBox.Show(Lang.T("This object type doesn't support Custom editing."), "Custom", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                customTemplateType = null;
                customTemplateID = null;
                return;
            }

            propertyGridCustom.SelectedObject = propertyObject;
            propertyGridCustom.Visible = true;

            comboBoxType.Enabled = false; // switching type after customizing would orphan the template object
            buttonCustom.Enabled = false;
            numericUpDownAmount.Enabled = true; // amount still applies: template + (Amount - 1) clones

            Height = MinimumSize.Height + 260;

            buttonOK.Text = Lang.GetText(eLang.buttonAddCustomMode);

            if (Globals.DarkMode)
            {
                DarkMode.Apply(this);
            }
        }

        private void propertyGridCustom_PropertySortChanged(object sender, EventArgs e)
        {
            if (propertyGridCustom.PropertySort == PropertySort.CategorizedAlphabetical)
            {
                propertyGridCustom.PropertySort = PropertySort.Categorized;
            }
        }

        /// <summary>
        /// Creates exactly one object of the given type using the same AddNewLineID() +
        /// Object3D + Nodes.Add pattern as buttonOK_Click, and returns its new ID. Used by
        /// Custom mode to materialize the template object that gets edited in propertyGridCustom.
        /// </summary>
        private ushort? CreateSingleObject(GroupType type)
        {
            switch (type)
            {
                case GroupType.ETS:
                    if (DataBase.FileETS.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeETS.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeETS.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.ETS, ObjLineRef = id });
                        DataBase.NodeETS.Expand();
                        return id;
                    }
                case GroupType.ITA:
                    if (DataBase.FileITA.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeITA.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeITA.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.ITA, ObjLineRef = id });
                        DataBase.NodeITA.Expand();
                        return id;
                    }
                case GroupType.AEV:
                    if (DataBase.FileAEV.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeAEV.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeAEV.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.AEV, ObjLineRef = id });
                        DataBase.NodeAEV.Expand();
                        return id;
                    }
                case GroupType.DSE:
                    if (DataBase.FileDSE.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeDSE.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeDSE.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.DSE, ObjLineRef = id });
                        DataBase.NodeDSE.Expand();
                        return id;
                    }
                case GroupType.FSE:
                    if (DataBase.FileFSE.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeFSE.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeFSE.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.FSE, ObjLineRef = id });
                        DataBase.NodeFSE.Expand();
                        return id;
                    }
                case GroupType.SAR:
                    if (DataBase.FileSAR.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeSAR.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeSAR.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.SAR, ObjLineRef = id });
                        DataBase.NodeSAR.Expand();
                        return id;
                    }
                case GroupType.EAR:
                    if (DataBase.FileEAR.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeEAR.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeEAR.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.EAR, ObjLineRef = id });
                        DataBase.NodeEAR.Expand();
                        return id;
                    }
                case GroupType.EMI:
                    if (DataBase.FileEMI.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeEMI.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeEMI.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.EMI, ObjLineRef = id });
                        DataBase.NodeEMI.Expand();
                        return id;
                    }
                case GroupType.SAT:
                case GroupType.EAT:
                    {
                        bool eat = type == GroupType.EAT;
                        NewAge_Collision_NodeGroup colGroup = eat ? DataBase.NodeEAT : DataBase.NodeSAT;
                        if ((eat ? DataBase.FileEAT : DataBase.FileSAT).Lines.Count >= Consts.AmountLimitCollision) return null;
                        ushort id = colGroup.ChangeAmountMethods.AddNewLineID();
                        colGroup.Nodes.Add(Object3D.CreateNewInstance(type, id));
                        colGroup.Expand();
                        return id;
                    }
                case GroupType.SHD:
                case GroupType.BLK_CONNECT:
                case GroupType.BLK_AREA:
                case GroupType.BLK_VOLUME:
                    {
                        NewAge_BLK_NodeGroup blkGroup = GetBlkGroup(type);
                        TreeNodeGroup shdOrBlk = type == GroupType.SHD ? (TreeNodeGroup)DataBase.NodeSHD : blkGroup;
                        if (CountOf(type) >= LimitOf(type)) return null;
                        ushort id = ((INodeChangeAmount)shdOrBlk).ChangeAmountMethods.AddNewLineID();
                        shdOrBlk.Nodes.Add(Object3D.CreateNewInstance(type, id));
                        shdOrBlk.Expand();
                        return id;
                    }
                case GroupType.ESE:
                    if (DataBase.FileESE.Lines.Count >= 10000) return null;
                    {
                        ushort id = DataBase.NodeESE.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeESE.Nodes.Add(new Object3D { Name = id.ToString(), Text = "", Group = GroupType.ESE, ObjLineRef = id });
                        DataBase.NodeESE.Expand();
                        return id;
                    }
                default:
                    return null; // LIT/EFF and other table-based types aren't supported by Custom yet
            }
        }

        /// <summary>
        /// Builds the same *Property wrapper MainForm uses for the PropertyGrid, for the given
        /// type/ID, wired to a no-op UpdateMethods since this form has no GL/TreeView.
        /// </summary>
        private object BuildPropertyObject(GroupType type, ushort id)
        {
            Class.ObjMethods.UpdateMethods noOp = NoOpUpdateMethods();

            switch (type)
            {
                case GroupType.ETS:
                    return new EtcModelProperty(id, noOp, DataBase.NodeETS.PropertyMethods);
                case GroupType.ITA:
                    return new SpecialProperty(id, noOp, DataBase.NodeITA.PropertyMethods);
                case GroupType.AEV:
                    return new SpecialProperty(id, noOp, DataBase.NodeAEV.PropertyMethods);
                case GroupType.DSE:
                    return new NewAge_DSE_Property(id, noOp, DataBase.NodeDSE.PropertyMethods);
                case GroupType.FSE:
                    return new NewAge_FSE_Property(id, noOp, DataBase.NodeFSE.PropertyMethods);
                case GroupType.SAR:
                    return new NewAge_ESAR_Property(id, noOp, DataBase.NodeSAR.PropertyMethods);
                case GroupType.EAR:
                    return new NewAge_ESAR_Property(id, noOp, DataBase.NodeEAR.PropertyMethods);
                case GroupType.EMI:
                    return new NewAge_EMI_Property(id, noOp, DataBase.NodeEMI.PropertyMethods);
                case GroupType.SAT:
                    return new NewAge_Collision_Property(id, noOp, false);
                case GroupType.EAT:
                    return new NewAge_Collision_Property(id, noOp, true);
                case GroupType.SHD:
                    return new NewAge_SHD_Property(id, noOp);
                case GroupType.BLK_CONNECT:
                    return new NewAge_BLK_Connect_Property(id, noOp);
                case GroupType.BLK_AREA:
                    return new NewAge_BLK_Area_Property(id, noOp);
                case GroupType.BLK_VOLUME:
                    return new NewAge_BLK_Volume_Property(id, noOp);
                case GroupType.ESE:
                    return new NewAge_ESE_Property(id, noOp, DataBase.NodeESE.PropertyMethods);
                default:
                    return null;
            }
        }

        /// <summary>
        /// Copies the raw bytes for one line from sourceID to targetID within the same
        /// GroupType's Lines dictionary. Every supported GroupType stores its lines as
        /// Dictionary&lt;ushort, byte[]&gt;, so this single helper covers all of them instead of
        /// needing a per-type copy routine.
        /// </summary>
        private static NewAge_BLK_NodeGroup GetBlkGroup(GroupType type)
        {
            if (type == GroupType.BLK_CONNECT) return DataBase.NodeBLKConnect;
            if (type == GroupType.BLK_AREA) return DataBase.NodeBLKArea;
            return DataBase.NodeBLKVolume;
        }

        // entries currently in the table / maximum the format allows (BLK: 32 blocks = one 32-bit word in the engine, AreaNo is a signed byte)
        private static int CountOf(GroupType type)
        {
            switch (type)
            {
                case GroupType.SHD: return DataBase.FileSHD.Lines.Count;
                case GroupType.BLK_CONNECT: return DataBase.FileBLK.Connect.Count;
                case GroupType.BLK_AREA: return DataBase.FileBLK.AreaInfo.Count;
                default: return DataBase.FileBLK.Volume.Count;
            }
        }

        private static int LimitOf(GroupType type)
        {
            switch (type)
            {
                case GroupType.SHD: return Consts.AmountLimitSHD;
                case GroupType.BLK_CONNECT: return 32;
                case GroupType.BLK_AREA: return 127;
                default: return Consts.AmountLimitBLKVolume;
            }
        }

        private void CloneLineBytes(GroupType type, ushort sourceID, ushort targetID)
        {
            Dictionary<ushort, byte[]> lines = null;

            switch (type)
            {
                case GroupType.ETS: lines = DataBase.FileETS.Lines; break;
                case GroupType.ITA: lines = DataBase.FileITA.Lines; break;
                case GroupType.AEV: lines = DataBase.FileAEV.Lines; break;
                case GroupType.DSE: lines = DataBase.FileDSE.Lines; break;
                case GroupType.FSE: lines = DataBase.FileFSE.Lines; break;
                case GroupType.SAR: lines = DataBase.FileSAR.Lines; break;
                case GroupType.EAR: lines = DataBase.FileEAR.Lines; break;
                case GroupType.EMI: lines = DataBase.FileEMI.Lines; break;
                case GroupType.ESE: lines = DataBase.FileESE.Lines; break;
                case GroupType.SHD: lines = DataBase.FileSHD.Lines; break;
                case GroupType.SAT: lines = DataBase.FileSAT.Lines; break;
                case GroupType.EAT: lines = DataBase.FileEAT.Lines; break;
                case GroupType.BLK_CONNECT: lines = DataBase.FileBLK.Connect; break;
                case GroupType.BLK_AREA: lines = DataBase.FileBLK.AreaInfo; break;
                case GroupType.BLK_VOLUME: lines = DataBase.FileBLK.Volume; break;
                case GroupType.LIT_GROUPS: lines = DataBase.FileLIT.LightGroups.Lines; break;
                case GroupType.LIT_ENTRYS: lines = DataBase.FileLIT.LightEntrys.Lines; break;
            }

            if (lines == null) return;
            if (!lines.TryGetValue(sourceID, out byte[] sourceBytes)) return;
            if (!lines.ContainsKey(targetID)) return;

            byte[] clone = new byte[sourceBytes.Length];
            Array.Copy(sourceBytes, clone, sourceBytes.Length);
            lines[targetID] = clone;
        }

        private void buttonOK_Click(object sender, EventArgs e)
        {
            buttonCancel.Enabled = false;
            buttonOK.Enabled = false;

            // Custom mode: the template object was already created (and edited) by
            // buttonCustom_Click. Here we only need to create (Amount - 1) additional objects of
            // the same type and clone the template's edited bytes onto every one of them.
            if (customTemplateType != null && customTemplateID != null)
            {
                int remaining = (int)numericUpDownAmount.Value - 1;
                for (int i = 0; i < remaining; i++)
                {
                    ushort? newID = CreateSingleObject(customTemplateType.Value);
                    if (newID == null) break; // hit the 10000 line limit
                    CloneLineBytes(customTemplateType.Value, customTemplateID.Value, newID.Value);
                }

                OnButtonOk_Click?.Invoke();
                Close();
                return;
            }

            if (comboBoxType.SelectedItem is GroupTypeObjForListBox gt)
            {
                if (gt.ID == GroupType.ETS)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (int i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileETS.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeETS.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.ETS;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else 
                        {
                            break;
                        }
                    }
                    DataBase.NodeETS.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeETS.Expand();
                }

                if (gt.ID == GroupType.ITA)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileITA.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeITA.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.ITA;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeITA.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeITA.Expand();
                }

                if (gt.ID == GroupType.AEV)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileAEV.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeAEV.ChangeAmountMethods.AddNewLineID();
                            if (gt is AevPreset preset) DataBase.NodeAEV.PropertyMethods.SetSpecialType(NewId, preset.AevType);
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.AEV;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeAEV.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeAEV.Expand();
                }

                if (gt.ID == GroupType.DSE)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileDSE.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeDSE.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.DSE;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeDSE.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeDSE.Expand();
                }

                if (gt.ID == GroupType.FSE)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileFSE.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeFSE.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.FSE;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeFSE.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeFSE.Expand();
                }

                if (gt.ID == GroupType.SAR)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileSAR.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeSAR.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.SAR;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeSAR.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeSAR.Expand();
                }

                if (gt.ID == GroupType.EAR)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileEAR.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeEAR.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.EAR;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeEAR.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeEAR.Expand();
                }

                if (gt.ID == GroupType.EMI)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileEMI.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeEMI.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.EMI;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeEMI.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeEMI.Expand();
                }

                if (gt.ID == GroupType.SAT || gt.ID == GroupType.EAT)
                {
                    bool eat = gt.ID == GroupType.EAT;
                    NewAge_Collision_NodeGroup colGroup = eat ? DataBase.NodeEAT : DataBase.NodeSAT;
                    File_Collision_Group colFile = eat ? DataBase.FileEAT : DataBase.FileSAT;
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (colFile.Lines.Count + nodes.Count >= Consts.AmountLimitCollision) break;
                        ushort NewId = colGroup.ChangeAmountMethods.AddNewLineID();
                        nodes.Add(Object3D.CreateNewInstance(gt.ID, NewId));
                        if (colFile.Lines.Count + nodes.Count < Consts.AmountLimitCollision)
                        {
                            // a wall is two faces: add the companion triangle so the new barrier is a full quad
                            ushort second = colFile.AddCompanionTriangle(NewId);
                            nodes.Add(Object3D.CreateNewInstance(gt.ID, second));
                        }
                    }
                    colGroup.Nodes.AddRange(nodes.ToArray());
                    colGroup.Expand();
                }

                if (gt.ID == GroupType.SHD || gt.ID == GroupType.BLK_CONNECT || gt.ID == GroupType.BLK_AREA || gt.ID == GroupType.BLK_VOLUME)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    TreeNodeGroup target = gt.ID == GroupType.SHD ? (TreeNodeGroup)DataBase.NodeSHD : GetBlkGroup(gt.ID);
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (CountOf(gt.ID) + nodes.Count >= LimitOf(gt.ID)) break;
                        ushort NewId = ((INodeChangeAmount)target).ChangeAmountMethods.AddNewLineID();
                        nodes.Add(Object3D.CreateNewInstance(gt.ID, NewId));
                    }
                    target.Nodes.AddRange(nodes.ToArray());
                    target.Expand();
                }

                if (gt.ID == GroupType.ESE)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileESE.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeESE.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.ESE;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeESE.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeESE.Expand();
                }

                if (gt.ID == GroupType.LIT_GROUPS)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileLIT.LightGroups.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeLIT_Groups.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.LIT_GROUPS;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeLIT_Groups.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeLIT_Groups.Expand();
                }

                if (gt.ID == GroupType.LIT_ENTRYS)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileLIT.LightEntrys.Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeLIT_Entrys.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.LIT_ENTRYS;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeLIT_Entrys.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeLIT_Entrys.Expand();
                }

                if (gt.ID == GroupType.EFF_EffectEntry_ForAdd_Table7 || gt.ID == GroupType.EFF_EffectEntry_ForAdd_Table8)
                {
                    if (!(effGroupPicker.SelectedItem is EffChoice group)) return;
                    var table = gt.ID == GroupType.EFF_EffectEntry_ForAdd_Table7 ? EffectEntryTableID.Table7 : EffectEntryTableID.Table8;
                    var entries = DataBase.FileEFF._TableEffectEntry;
                    var nodes = DataBase.NodeEFF_EffectEntry;
                    for (int i = 0; i < numericUpDownAmount.Value && entries.EffectEntry.Count < Consts.AmountLimitEFF_EffectEntry; i++)
                    {
                        ushort id = entries.AddEffectEntry(table, group.Id);
                        nodes.Nodes.Add(Object3D.CreateNewInstance(GroupType.EFF_EffectEntry, id));
                    }
                    nodes.Expand();
                }

                if (gt.ID == GroupType.EFF_Table7_Effect_0 || gt.ID == GroupType.EFF_Table8_Effect_1)
                {
                    var table = gt.ID == GroupType.EFF_Table7_Effect_0 ? EffectEntryTableID.Table7 : EffectEntryTableID.Table8;
                    var groups = table == EffectEntryTableID.Table7 ? DataBase.NodeEFF_Table7_Effect_0 : DataBase.NodeEFF_Table8_Effect_1;
                    ushort ear = ((EffChoice)effEarPicker.SelectedItem).Id;
                    for (int i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        var added = DataBase.FileEFF.CreateEffectGroup(table, earLink: ear);
                        if (!added.HasValue) break;
                        groups.Nodes.Add(Object3D.CreateNewInstance(gt.ID, added.Value.GroupId));
                        if (added.Value.EarId is ushort earId)
                            DataBase.NodeEFF_Table2.Nodes.Add(Object3D.CreateNewInstance(GroupType.EFF_Table2, earId));
                    }
                    groups.Expand();
                }

                if (gt.ID == GroupType.EFF_Table9)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileEFF._Table9.Table9Lines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeEFF_Table9.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.EFF_Table9;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeEFF_Table9.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeEFF_Table9.Expand();
                }

                if (gt.ID == GroupType.EFF_Table0)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileEFF._Table0.TableLines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeEFF_Table0.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.EFF_Table0;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeEFF_Table0.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeEFF_Table0.Expand();
                }

                if (gt.ID == GroupType.EFF_Table1)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileEFF._Table1.TableLines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeEFF_Table1.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.EFF_Table1;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeEFF_Table1.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeEFF_Table1.Expand();
                }

                if (gt.ID == GroupType.EFF_Table2)
                {
                    if (!(effGroupPicker.SelectedItem is EffChoice group) || !(effEarPicker.SelectedItem is EffChoice ear)) return;
                    var table = DataBase.FileEFF._Table2;
                    bool existed = table.FindEarRow(group.Id).HasValue;
                    ushort id = table.SetEarRow(group.Id, ear.Id);
                    if (!existed) DataBase.NodeEFF_Table2.Nodes.Add(Object3D.CreateNewInstance(GroupType.EFF_Table2, id));
                    DataBase.NodeEFF_Table2.Expand();
                }

                if (gt.ID == GroupType.EFF_Table3)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileEFF._Table3.TableLines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeEFF_Table3.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.EFF_Table3;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeEFF_Table3.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeEFF_Table3.Expand();
                }

                if (gt.ID == GroupType.EFF_Table4)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileEFF._Table4.TableLines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeEFF_Table4.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.EFF_Table4;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeEFF_Table4.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeEFF_Table4.Expand();
                }

                if (gt.ID == GroupType.EFF_Table6)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileEFF._Table6.TableLines.Count < 10000)
                        {
                            ushort NewId = DataBase.NodeEFF_Table6.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.EFF_Table6;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeEFF_Table6.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeEFF_Table6.Expand();
                }

                if (gt.ID == GroupType.AVL)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileAVL.Locks.Count < Consts.AmountLimitAVL)
                        {
                            ushort NewId = DataBase.NodeAVL.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.AVL;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeAVL.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeAVL.Expand();
                }

                if (gt.ID == GroupType.SMX)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileSMX.Entries.Count < Consts.AmountLimitSMX)
                        {
                            ushort NewId = DataBase.NodeSMX.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.SMX;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeSMX.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeSMX.Expand();
                    FileManager.ApplySmxToRoom();
                }

                if (gt.ID == GroupType.RTP)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileRTP.Nodes.Count < Consts.AmountLimitRTP)
                        {
                            ushort NewId = DataBase.NodeRTP.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.RTP;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeRTP.Nodes.AddRange(nodes.ToArray());
                    DataBase.NodeRTP.Expand();
                }

                if (gt.ID == GroupType.OSD)
                {
                    for (int i = 0; i < numericUpDownAmount.Value && DataBase.FileOSD.Lines.Count < 1000; i++)
                    {
                        ushort NewId = DataBase.NodeOSD.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeOSD.Nodes.Add(Object3D.CreateNewInstance(GroupType.OSD, NewId));
                    }
                    DataBase.NodeOSD.Expand();
                }

                if (gt.ID == GroupType.ANM)
                {
                    for (int i = 0; i < numericUpDownAmount.Value && DataBase.FileANM.Lines.Count < File_ANM_Group.MaxRecords; i++)
                    {
                        ushort NewId = DataBase.NodeANM.ChangeAmountMethods.AddNewLineID();
                        DataBase.NodeANM.Nodes.Add(Object3D.CreateNewInstance(GroupType.ANM, NewId));
                    }
                    DataBase.NodeANM.Expand();
                }

                if (gt.ID == GroupType.MDT)
                {
                    for (int i = 0; i < numericUpDownAmount.Value && DataBase.FileMDT.Count < File_MDT_Group.MaxMessages; i++) DataBase.FileMDT.Add(null);
                    FileManager.RebuildNodesMDT();
                    DataBase.NodeMDT.Expand();
                }

                if (gt.ID == GroupType.SLD && DataBase.FileSLD.Lines.Count == 0)
                {
                    ushort NewId = DataBase.NodeSLD.ChangeAmountMethods.AddNewLineID(); // one only, whatever the Amount box says
                    DataBase.NodeSLD.Nodes.Add(Object3D.CreateNewInstance(GroupType.SLD, NewId));
                    DataBase.NodeSLD.Expand();
                }

                if (gt.ID == GroupType.CAM)
                {
                    for (int i = 0; i < numericUpDownAmount.Value && DataBase.FileCAM.Cameras.Count < Consts.AmountLimitCAM; i++)
                    {
                        ushort position = DataBase.NodeCAM.ChangeAmountMethods.AddNewLineID();
                        int entry = DataBase.FileCAM.EntryOfCamNode(position);
                        if (entry >= 0) AddedCameraEntries.Add(entry);
                    }
                    DataBase.NodeCAM.Expand();
                }

                if (gt.ID == GroupType.CAM_ZONE)
                {
                    List<Object3D> nodes = new List<Object3D>();
                    for (ushort i = 0; i < numericUpDownAmount.Value; i++)
                    {
                        if (DataBase.FileCAM.Zones.Count < Consts.AmountLimitCAM && DataBase.FileCAM.Cameras.Count < Consts.AmountLimitCAM)
                        {
                            ushort NewId = DataBase.NodeCAM_Zone.ChangeAmountMethods.AddNewLineID();
                            Object3D o = new Object3D();
                            o.Name = NewId.ToString();
                            o.Text = "";
                            o.Group = GroupType.CAM_ZONE;
                            o.ObjLineRef = NewId;
                            nodes.Add(o);
                        }
                        else
                        {
                            break;
                        }
                    }
                    DataBase.NodeCAM_Zone.Expand();
                }
            }
            OnButtonOk_Click?.Invoke();
            Close();
        }

        private void AddNewObjForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        }

        private void StartUpdateTranslation() 
        {
            this.Text = Lang.GetText(eLang.AddNewObjForm);
            buttonCancel.Text = Lang.GetText(eLang.buttonCancel);
            buttonOK.Text = Lang.GetText(eLang.buttonOK);
            labelAmountInfo.Text = Lang.GetText(eLang.labelAmountInfo);
            labelTypeInfo.Text = Lang.GetText(eLang.labelTypeInfo);
            buttonCustom.Text = Lang.GetText(eLang.buttonCustom);
        }

        /// <summary>
        /// Custom-draws comboBoxType's dropdown list so it follows dark mode (matching
        /// GridComboBox's approach). Without this, the dropdown list always renders with
        /// the OS-default light background regardless of dark mode, making the text
        /// unreadable when dark mode is on.
        /// </summary>
        private void comboBoxType_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) { return; }

            Color backColor = Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(45) : System.Drawing.SystemColors.Window;
            bool isSelected = e.State.HasFlag(DrawItemState.Selected);

            e.Graphics.FillRectangle(new SolidBrush(isSelected ? Re4QuadExtremeEditor.src.DarkMode.AccentColor : backColor), e.Bounds);

            Color textColor = isSelected ? Color.Black : (Globals.DarkMode ? Color.White : Color.Black);
            e.Graphics.DrawString(comboBoxType.Items[e.Index].ToString(), e.Font, new SolidBrush(textColor), e.Bounds.Left, e.Bounds.Top);

            e.DrawFocusRectangle();
        }
    }
}
