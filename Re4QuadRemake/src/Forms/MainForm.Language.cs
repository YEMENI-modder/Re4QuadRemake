using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.MyProperty;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.SMX;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor
{
    /// <summary>Another language without a restart: the open files, the selection, the camera and Undo stay as they are.</summary>
    public partial class MainForm
    {
        /// <summary>Reads the language chosen in Globals.BackupConfigs and changes every text of the open windows to it.</summary>
        public void ApplyLanguage()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                var oldText = new Dictionary<eLang, string>(Lang.Text);
                var oldStrings = new Dictionary<string, string>(Lang.Strings);

                Lang.Reset();
                Utils.StartLoadLangFile();
                EmEquip.Clear();
                Utils.StartSetListBoxsProperty();
                Utils.ReloadJsonFiles(); // names of enemies, items, models and rooms

                // the property grid keeps names that it already read
                LangCategoryAttribute.ForgetTexts();
                System.ComponentModel.TypeDescriptor.Refresh(typeof(MainForm).Assembly);
                ForgetPropertyTexts(typeof(NoneProperty));
                ForgetPropertyTexts(typeof(SmxEditableEntry));

                Dictionary<string, string> titles = TextChanges(new Dictionary<eLang, string>(), oldStrings); // the titles of the file dialogs have no key
                Dictionary<string, string> changes = TextChanges(oldText, oldStrings);
                foreach (Form form in Application.OpenForms.Cast<Form>().Where(f => !(f is SplashScreenForm)).ToArray())
                {
                    ChangeTexts(form, changes);
                }
                foreach (TreeNode node in treeViewObjs.Nodes) { node.Text = Change(node.Text, changes); }
                ChangeTexts(treeMenu.Items, changes);
                foreach (var field in typeof(MainForm).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                {
                    FileDialog dialog = typeof(FileDialog).IsAssignableFrom(field.FieldType) ? field.GetValue(this) as FileDialog : null;
                    if (dialog != null) { dialog.Title = titles.ContainsKey(dialog.Title) ? titles[dialog.Title] : Change(dialog.Title, changes); }
                }

                foreach (var map in OpenMaps.All) { map.Name = Change(map.Name, changes); }
                ShowMaps();

                StartUpdateTranslation();
                cameraMove.StartUpdateTranslation();
                objectMove.StartUpdateTranslation();
                RefreshShortcutHints();

                foreach (Form form in Application.OpenForms.Cast<Form>().ToArray()) { ArabicFont.SwitchFonts(form); }
                ArabicFont.SwitchFonts(treeMenu);
                foreach (TreeNode node in treeViewObjs.Nodes) { ChangeNodeFonts(node); }

                RefreshSelectedProperties();
                FixMenuStripOverlap();
                treeViewObjs.Refresh();
                glControl.Invalidate();
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        /// <summary>The rows of these types are kept by .NET, with the category and the description that they had first.</summary>
        private static void ForgetPropertyTexts(Type type)
        {
            var kept = typeof(System.ComponentModel.MemberDescriptor).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Where(f => f.FieldType == typeof(string) && (f.Name.EndsWith("category") || f.Name.EndsWith("description"))).ToArray();
            foreach (System.ComponentModel.PropertyDescriptor row in System.ComponentModel.TypeDescriptor.GetProperties(type))
            {
                foreach (var text in kept) { text.SetValue(row, null); }
            }
        }

        /// <summary>The same objects again, with the names of the new language. The selection does not change.</summary>
        private void RefreshSelectedProperties()
        {
            var selected = treeViewObjs.SelectedNodes;
            Object3D node = DataBase.LastSelectNode as Object3D;
            if (selected != null && selected.Count > 1) { propertyGridObjs.SelectedObject = new MultiSelectProperty(selected.Values.ToList(), updateMethods); }
            else if (selected != null && selected.Count == 1 && node != null) { propertyGridObjs.SelectedObject = PropertyFactory.Create(node, updateMethods) ?? none; }
            else
            {
                propertyGridObjs.SelectedObject = null; // the same object does not make the rows again
                propertyGridObjs.SelectedObject = none;
            }
        }

        private static void ChangeNodeFonts(TreeNode node)
        {
            node.NodeFont = Globals.TreeNodeFontText;
            foreach (TreeNode child in node.Nodes) { if (child.NodeFont != null) { ChangeNodeFonts(child); } }
        }

        /// <summary>Text on the screen -> text of the new language.</summary>
        private static Dictionary<string, string> TextChanges(Dictionary<eLang, string> oldText, Dictionary<string, string> oldStrings)
        {
            var changes = new Dictionary<string, string>();
            Action<string, string> add = (from, to) =>
            {
                if (string.IsNullOrWhiteSpace(from) || string.IsNullOrEmpty(to) || changes.ContainsKey(from)) return;
                changes.Add(from, to);
            };
            foreach (var pair in oldText) { add(pair.Value, Lang.GetText(pair.Key)); }
            foreach (var pair in oldStrings.Count != 0 ? oldStrings : Lang.Strings.ToDictionary(p => p.Key, p => p.Key)) { add(pair.Value, Lang.T(pair.Key)); }
            return changes;
        }

        private static string Change(string text, Dictionary<string, string> changes)
        {
            string changed;
            return text != null && changes.TryGetValue(text, out changed) ? changed : text;
        }

        private static void ChangeTexts(Control control, Dictionary<string, string> changes)
        {
            if (!(control is TextBoxBase) && !(control is ListControl) && !(control is ToolStrip))
            {
                string text = Change(control.Text, changes);
                if (text != control.Text) { control.Text = text; }
            }
            ToolStrip strip = control as ToolStrip;
            if (strip != null) { ChangeTexts(strip.Items, changes); }
            foreach (Control child in control.Controls) { ChangeTexts(child, changes); }
        }

        private static void ChangeTexts(ToolStripItemCollection items, Dictionary<string, string> changes)
        {
            foreach (ToolStripItem item in items)
            {
                item.Text = Change(item.Text, changes);
                if (!string.IsNullOrEmpty(item.ToolTipText)) { item.ToolTipText = Change(item.ToolTipText, changes); }
                ToolStripDropDownItem menu = item as ToolStripDropDownItem;
                if (menu != null) { ChangeTexts(menu.DropDownItems, changes); }
            }
        }
    }
}
