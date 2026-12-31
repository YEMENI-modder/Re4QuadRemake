using System;
using System.Drawing;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>
    /// Read-only reference listing every keyboard shortcut in the editor, grouped by category.
    /// Purely informational - no settings here. Opened from Misc -> Shortcuts.
    ///
    /// Redesigned to match OptionsForm's visual language: a bold page title with a one-line
    /// subtitle underneath, then the content (here, a single ListView) framed inside a card
    /// (XGroupBox) with the same padding/border treatment OptionsForm's section cards use,
    /// instead of a bare borderless ListView floating directly on the form background.
    /// </summary>
    public partial class ShortcutsForm : Form
    {
        // 8px-based layout grid, same values OptionsForm/WelcomeWizardForm use, so spacing
        // reads consistently across every redesigned window in the app.
        private static class Layout
        {
            public const int ContentMargin = 28;
            public const int Gap = 16;
            public const int TitleHeight = 25;
        }

        public ShortcutsForm()
        {
            Text = Lang.GetText(eLang.ShortcutsFormTitle);
            StartPosition = FormStartPosition.CenterScreen;
            // Resizable + maximizable (the card is anchored to all four edges, so it just grows).
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(420, 360);
            MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(520, 620);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

            Label labelTitle = new Label
            {
                AutoSize = true,
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(15F, FontStyle.Bold),
                Location = new Point(Layout.ContentMargin, Layout.ContentMargin),
                Text = Lang.GetText(eLang.ShortcutsFormTitle),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            Label labelSubtitle = new Label
            {
                AutoSize = true,
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F),
                Location = new Point(Layout.ContentMargin + 1, Layout.ContentMargin + labelTitle.PreferredHeight + 4),
                Text = Lang.GetText(eLang.ShortcutsFormSubtitle),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            int cardTop = Layout.ContentMargin + labelTitle.PreferredHeight + 4 + labelSubtitle.PreferredHeight + Layout.Gap;

            PowerLib.WinForms.Controls.XGroupBox cardListView = new PowerLib.WinForms.Controls.XGroupBox
            {
                Text = Lang.GetText(eLang.ShortcutsFormCardTitle),
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, FontStyle.Bold),
                Location = new Point(Layout.ContentMargin, cardTop),
                Size = new Size(ClientSize.Width - 2 * Layout.ContentMargin, ClientSize.Height - cardTop - Layout.ContentMargin - 44),
                Padding = new Padding(12, 8, 12, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            ListView listView = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                BorderStyle = BorderStyle.None,
                Location = new Point(3, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            listView.Columns.Add(Lang.GetText(eLang.ShortcutsColumnShortcut), 140);
            listView.Columns.Add(Lang.GetText(eLang.ShortcutsColumnAction), 300);
            // Sized once the card's own content area is known, instead of a hand-picked
            // constant, so the ListView's initial size tracks the card exactly. Anchor (set
            // above) keeps the ListView itself in sync on later resizes the same way
            // OptionsForm's cards track their page, but ListView columns don't auto-resize
            // with their control, so the Action column is re-fit on every resize below.
            listView.Size = new Size(cardListView.DisplayRectangle.Width - 6, cardListView.DisplayRectangle.Height - 14);
            listView.Columns[1].Width = listView.Width - listView.Columns[0].Width - 24;
            listView.Resize += (s, e) =>
            {
                int actionWidth = listView.Width - listView.Columns[0].Width - 24;
                if (actionWidth > 20) listView.Columns[1].Width = actionWidth;
            };

            PowerLib.WinForms.Controls.XButton buttonClose = new PowerLib.WinForms.Controls.XButton
            {
                Text = Lang.GetText(eLang.ShortcutsButtonClose),
                Location = new Point(ClientSize.Width - Layout.ContentMargin - 100, ClientSize.Height - 44),
                Size = new Size(100, 28),
                RoundedRectangleCornerRadius = 6,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            buttonClose.Click += (s, e) => Close();

            // below the title strip, filling the rest of the card's content area
            listView.Location = new Point(cardListView.Padding.Left, cardListView.DisplayRectangle.Top + 6);
            listView.Size = new Size(cardListView.Width - cardListView.Padding.Horizontal, cardListView.Height - listView.Top - cardListView.Padding.Bottom - 4);
            cardListView.Controls.Add(listView);

            Controls.Add(labelTitle);
            Controls.Add(labelSubtitle);
            Controls.Add(cardListView);
            Controls.Add(buttonClose);

            // editable shortcuts: select a row and press Change (or double click it)
            PowerLib.WinForms.Controls.XButton buttonChange = new PowerLib.WinForms.Controls.XButton
            {
                Text = Lang.GetText(eLang.ShortcutsButtonChange),
                Location = new Point(Layout.ContentMargin, ClientSize.Height - 44),
                Size = new Size(100, 28),
                RoundedRectangleCornerRadius = 6,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            PowerLib.WinForms.Controls.XButton buttonReset = new PowerLib.WinForms.Controls.XButton
            {
                Text = Lang.GetText(eLang.ShortcutsButtonReset),
                Location = new Point(Layout.ContentMargin + 108, ClientSize.Height - 44),
                Size = new Size(100, 28),
                RoundedRectangleCornerRadius = 6,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            PowerLib.WinForms.Controls.XButton buttonResetAll = new PowerLib.WinForms.Controls.XButton
            {
                Text = Lang.GetText(eLang.ShortcutsButtonResetAll),
                Location = new Point(Layout.ContentMargin + 216, ClientSize.Height - 44),
                Size = new Size(110, 28),
                RoundedRectangleCornerRadius = 6,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            Controls.Add(buttonChange);
            Controls.Add(buttonReset);
            Controls.Add(buttonResetAll);

            buttonChange.Click += (s, e) => ChangeSelected(listView);
            listView.DoubleClick += (s, e) => ChangeSelected(listView);
            buttonReset.Click += (s, e) =>
            {
                string id = SelectedActionId(listView);
                if (id == null) return;
                ShortcutManager.Reset(id);
                FillList(listView);
            };
            buttonResetAll.Click += (s, e) =>
            {
                ShortcutManager.ResetAll();
                FillList(listView);
            };

            FillList(listView);

            if (Globals.DarkMode)
            {
                Re4QuadExtremeEditor.src.DarkMode.Apply(this);

                // ListView's own BackColor/ForeColor aren't among the types DarkMode.ApplyToControl
                // special-cases, so (as before the redesign) they're set directly here.
                listView.BackColor = Re4QuadExtremeEditor.src.DarkMode.Shade(20);
                listView.ForeColor = Re4QuadExtremeEditor.src.DarkMode.ForeColor;
            }
            else
            {
                listView.BackColor = Color.FromArgb(252, 252, 252);
            }
        }

        private string SelectedActionId(ListView listView)
        {
            if (listView.SelectedItems.Count == 0) return null;
            return listView.SelectedItems[0].Tag as string;
        }

        private void ChangeSelected(ListView listView)
        {
            string id = SelectedActionId(listView);
            if (id == null) return;
            ShortcutManager.ShortcutAction action = ShortcutManager.Find(id);
            if (action == null) return;

            using (ShortcutCaptureForm capture = new ShortcutCaptureForm(action.Name, action.Current))
            {
                if (capture.ShowDialog(this) != DialogResult.OK) return;

                string error;
                if (!ShortcutManager.TrySet(id, capture.CapturedKeys, out error))
                {
                    MessageBox.Show(error, Lang.GetText(eLang.ShortcutsFormTitle), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            FillList(listView);
        }

        /// <summary>Fills the list from ShortcutManager (menu items grouped by their top menu, then the editor shortcuts) plus the fixed keys.</summary>
        private void FillList(ListView listView)
        {
            string selectedId = SelectedActionId(listView);

            listView.BeginUpdate();
            listView.Items.Clear();

            string lastGroup = null;
            foreach (ShortcutManager.ShortcutAction action in ShortcutManager.GroupedActions())
            {
                if (action.Group != lastGroup)
                {
                    AddSection(listView, "-- " + action.Group + " --", null);
                    lastGroup = action.Group;
                }
                ListViewItem item = new ListViewItem(new[] { ShortcutManager.ToText(action.Current), action.Name });
                item.Tag = action.Id;
                if (action.Current != action.Default)
                {
                    item.Font = Re4QuadExtremeEditor.src.AppFonts.WithStyle(listView.Font, FontStyle.Bold); // changed from the default
                }
                listView.Items.Add(item);
                if (action.Id == selectedId) item.Selected = true;
            }

            AddSection(listView, "-- " + Lang.GetText(eLang.ShortcutsSectionFixed) + " --", null);
            AddShortcut(listView, "W / A / S / D", Lang.GetText(eLang.ShortcutsFixedMoveCamera));
            AddShortcut(listView, "Right-click + drag", Lang.GetText(eLang.ShortcutsFixedLookAround));
            AddShortcut(listView, "Escape", Lang.GetText(eLang.ShortcutsFixedExitCameraView));

            // First column wide enough for the longest key combo with the real list font.
            int keyColWidth = 140;
            foreach (ListViewItem it in listView.Items)
            {
                keyColWidth = Math.Max(keyColWidth, TextRenderer.MeasureText(it.Text, listView.Font).Width + 28);
            }
            listView.Columns[0].Width = keyColWidth;
            listView.Columns[1].Width = Math.Max(120, listView.Width - keyColWidth - 24);

            listView.EndUpdate();
        }

        private void AddSection(ListView listView, string title, string unused)
        {
            ListViewItem item = new ListViewItem(new[] { title, "" });
            item.Font = Re4QuadExtremeEditor.src.AppFonts.WithStyle(listView.Font, FontStyle.Bold);
            if (Globals.DarkMode)
            {
                item.ForeColor = Re4QuadExtremeEditor.src.DarkMode.AccentText;
            }
            listView.Items.Add(item);
        }

        private void AddShortcut(ListView listView, string keys, string action)
        {
            listView.Items.Add(new ListViewItem(new[] { keys, action }));
        }
    }
}
