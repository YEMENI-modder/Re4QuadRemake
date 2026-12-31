using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    // The "UI Editor" page: the order of the file types in the menus.
    public partial class OptionsForm
    {
        private Panel tabPageUiEditor;
        private ComboBox comboBoxMenuToSort;
        private ListBox listBoxMenuOrder;
        private Dictionary<string, List<string>> editedMenuOrder;
        private List<string> shownMenuOrder; // the names behind the rows of the list

        private void InitUiEditorPage()
        {
            editedMenuOrder = (Globals.BackupConfigs.MenuOrder ?? new Dictionary<string, List<string>>()).ToDictionary(p => p.Key, p => new List<string>(p.Value));

            var title = new Label { AutoSize = true, Font = labelPageModelsTitle.Font, Location = labelPageModelsTitle.Location, Text = Lang.T("UI Editor") };
            var subtitle = new Label { AutoSize = true, Font = labelPageModelsSubtitle.Font, Location = labelPageModelsSubtitle.Location, Text = Lang.T("Choose the order of the file types in the menus.") };
            var card = new PowerLib.WinForms.Controls.XGroupBox
            {
                Text = Lang.T("Order of the files"),
                Font = groupBoxLoadItaModels.Font,
                Anchor = groupBoxLoadItaModels.Anchor,
                Padding = groupBoxLoadItaModels.Padding,
                Size = new Size(groupBoxLoadItaModels.Width, 330),
                Location = new Point(28, 88),
            };

            const int left = 16, buttonWidth = 110;
            comboBoxMenuToSort = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = comboBoxLoadModelIta.Font };
            comboBoxMenuToSort.Items.AddRange(new object[] { MenuTitle(eLang.toolStripMenuItemOpen), MenuTitle(eLang.toolStripMenuItemSave),
                MenuTitle(eLang.Designer_MainForm_toolStripMenuItemSaveAs), MenuTitle(eLang.toolStripMenuItemClear), Lang.T("Load Files") });
            listBoxMenuOrder = new ListBox { IntegralHeight = false, Font = comboBoxLoadModelIta.Font };
            var buttons = new Control[]
            {
                PresetUi.AutoButton(Lang.T("Move Up"), () => MoveMenuRow(-1)),
                PresetUi.AutoButton(Lang.T("Move Down"), () => MoveMenuRow(1)),
                PresetUi.AutoButton(Lang.T("To The Top"), () => MoveMenuRow(int.MinValue)),
                PresetUi.AutoButton(Lang.T("To The End"), () => MoveMenuRow(int.MaxValue)),
                PresetUi.AutoButton(Lang.T("Original Order"), ResetMenuOrder),
            };
            int width = Math.Max(buttonWidth, buttons.Max(b => b.Width));
            comboBoxMenuToSort.Location = new Point(left, 8);
            listBoxMenuOrder.Location = new Point(left, 40);
            for (int i = 0; i < buttons.Length; i++) { buttons[i].Width = width; buttons[i].Top = 40 + i * 34; }
            card.Controls.Add(comboBoxMenuToSort);
            card.Controls.Add(listBoxMenuOrder);
            card.Controls.AddRange(buttons);
            Action place = () =>
            {
                int right = card.Width - left;
                foreach (Control b in buttons) b.Left = right - width;
                comboBoxMenuToSort.Width = listBoxMenuOrder.Width = Math.Max(80, right - width - 10 - comboBoxMenuToSort.Left);
                listBoxMenuOrder.Height = Math.Max(80, card.Height - listBoxMenuOrder.Top - 14);
            };
            card.SizeChanged += (s, e) => place();
            place();

            tabPageUiEditor = new Panel { AutoScroll = true, Dock = DockStyle.Fill, Padding = tabPageLoadModels.Padding, Visible = false, Name = "tabPageUiEditor" };
            tabPageUiEditor.Controls.Add(card);
            tabPageUiEditor.Controls.Add(subtitle);
            tabPageUiEditor.Controls.Add(title);
            panelPages.Controls.Add(tabPageUiEditor);
            tabPageUiEditor.SizeChanged += (s, e) => LayoutPages();

            comboBoxMenuToSort.SelectedIndexChanged += (s, e) => ShowMenuOrder(0);
            comboBoxMenuToSort.SelectedIndex = 0;
            listBoxMenuOrder.KeyDown += (s, e) =>
            {
                if (!e.Control || e.KeyCode != Keys.Up && e.KeyCode != Keys.Down) return;
                MoveMenuRow(e.KeyCode == Keys.Up ? -1 : 1);
                e.Handled = true;
            };
        }

        private static string MenuTitle(eLang key) { return Lang.GetText(key).Replace("&", ""); }

        private string MenuToSort { get { return MenuOrder.Menus[comboBoxMenuToSort.SelectedIndex]; } }

        private bool loadFilesListed;

        private void ShowMenuOrder(int select)
        {
            if (MenuToSort == MenuOrder.Load && !loadFilesListed)
            {
                using (new SelectRoomForm()) { } // it registers its list when it is made
                loadFilesListed = true;
            }
            List<string> wanted;
            editedMenuOrder.TryGetValue(MenuToSort, out wanted);
            List<KeyValuePair<string, string>> entries = MenuOrder.Entries(MenuToSort, wanted);
            shownMenuOrder = entries.Select(e => e.Key).ToList();
            listBoxMenuOrder.BeginUpdate();
            listBoxMenuOrder.Items.Clear();
            listBoxMenuOrder.Items.AddRange(entries.Select(e => (object)e.Value).ToArray());
            if (entries.Count != 0) listBoxMenuOrder.SelectedIndex = Math.Max(0, Math.Min(entries.Count - 1, select));
            listBoxMenuOrder.EndUpdate();
        }

        /// <summary>By this many rows; MinValue = to the top, MaxValue = to the end.</summary>
        private void MoveMenuRow(int by)
        {
            int from = listBoxMenuOrder.SelectedIndex;
            if (from < 0) return;
            int last = shownMenuOrder.Count - 1;
            int to = by == int.MinValue ? 0 : by == int.MaxValue ? last : Math.Max(0, Math.Min(last, from + by));
            if (to == from) return;
            string name = shownMenuOrder[from];
            shownMenuOrder.RemoveAt(from);
            shownMenuOrder.Insert(to, name);
            editedMenuOrder[MenuToSort] = shownMenuOrder;
            ShowMenuOrder(to);
        }

        private void ResetMenuOrder()
        {
            editedMenuOrder.Remove(MenuToSort);
            ShowMenuOrder(0);
        }

        private void SaveUiEditorPage()
        {
            Globals.BackupConfigs.MenuOrder = editedMenuOrder;
            MenuOrder.ApplyAll();
        }
    }
}
