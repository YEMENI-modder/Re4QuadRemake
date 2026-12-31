using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Customizable keyboard shortcuts (Misc > Shortcuts).
    ///
    /// Two kinds of actions are handled in one place:
    ///  - menu items that have a ShortcutKeys (F1..F9, Ctrl+D, ...): collected automatically from the menu.
    ///    A combination WinForms accepts (modifier or function key) is applied to the item as before;
    ///    a bare key such as "G" is not a valid ShortcutKeys, so the item gets none and MainForm_KeyDown
    ///    runs it through TryRunMenuShortcut.
    ///  - shortcuts written by hand in MainForm_KeyDown (Undo, Save, H, ...): MainForm asks Is("Id", e).
    /// Only the changed ones are saved, in data\Shortcuts.cfg (one "Id=KeysValue" per line).
    /// </summary>
    public static class ShortcutManager
    {
        public class ShortcutAction
        {
            public string Id;
            public string Group;
            public Keys Default;
            public Keys Current;
            public ToolStripMenuItem Item;   // linked menu item (null for manual ones without a menu entry)
            public bool Manual;              // handled in MainForm_KeyDown through Is()
            public eLang NameKey;
            public bool UseNameKey;

            public string Name
            {
                get { return UseNameKey ? Lang.GetText(NameKey) : CleanText(Item != null ? Item.Text : Id); }
            }
        }

        private const string FilePath = @"data\Shortcuts.cfg";
        private static readonly List<ShortcutAction> actions = new List<ShortcutAction>();

        /// <summary>All actions, with the ones of the same group next to each other.</summary>
        public static List<ShortcutAction> GroupedActions()
        {
            return actions.GroupBy(a => a.Group).SelectMany(g => g).ToList();
        }

        public static ShortcutAction Find(string id)
        {
            return actions.FirstOrDefault(a => a.Id == id);
        }

        public static void Initialize(MenuStrip menu)
        {
            actions.Clear();

            List<ToolStripMenuItem> all = new List<ToolStripMenuItem>();
            Collect(menu.Items, all);

            foreach (ToolStripMenuItem mi in all)
            {
                if (mi.ShortcutKeys == Keys.None || mi.Name == "toolStripMenuItemClose" || mi.Name == "toolStripMenuItemAddNewObj") continue; // Alt+F4 stays a system key
                actions.Add(new ShortcutAction
                {
                    Id = mi.Name,
                    Group = TopLevelText(mi),
                    Default = mi.Name == "toolStripMenuItemMoveToCamera" ? Keys.T : mi.ShortcutKeys,
                    Current = mi.Name == "toolStripMenuItemMoveToCamera" ? Keys.T : mi.ShortcutKeys,
                    Item = mi
                });
            }

            var addObject = Named(all, "toolStripMenuItemAddNewObj");
            if (addObject != null)
            {
                addObject.ShortcutKeys = Keys.None;
                actions.Add(new ShortcutAction
                {
                    Id = addObject.Name, Group = TopLevelText(addObject), Default = Keys.Control | Keys.A,
                    Current = Keys.Control | Keys.A, Item = addObject, Manual = true
                });
            }

            string editor = Lang.GetText(eLang.ShortcutsSectionEditor);
            AddManual("Undo", eLang.ShortcutName_Undo, Keys.Control | Keys.Z, null, editor);
            AddManual("Redo", eLang.ShortcutName_Redo, Keys.Control | Keys.Shift | Keys.Z, null, editor);
            AddManual("SaveAll", eLang.ShortcutName_SaveAll, Keys.Control | Keys.S, Named(all, "toolStripMenuItemSaveAll"), editor);
            AddManual("SaveProject", eLang.ShortcutName_SaveProject, Keys.Control | Keys.Shift | Keys.S, Named(all, "toolStripMenuItemSaveProject"), editor);
            AddManual("CameraFly", eLang.ShortcutName_CameraFly, Keys.Alt | Keys.D1, null, editor);
            AddManual("CameraOrbit", eLang.ShortcutName_CameraOrbit, Keys.Alt | Keys.D2, null, editor);
            AddManual("ToggleCamView", eLang.ShortcutName_ToggleCamView, Keys.Control | Keys.E, Named(all, "toolStripMenuItemCamView"), editor);
            AddManual("SnapCam", eLang.ShortcutName_SnapCam, Keys.Control | Keys.Alt | Keys.S, null, editor);
            AddManual("PlayCam", eLang.ShortcutName_PlayCam, Keys.Control | Keys.Shift | Keys.E, Named(all, "toolStripMenuItemPlayCam"), editor);
            AddManual("HideSelected", eLang.ShortcutName_HideSelected, Keys.H, null, editor);
            AddManual("LiteralHide", eLang.ShortcutName_LiteralHide, Keys.Control | Keys.H, null, editor);
            AddManual("ClearAll", eLang.ShortcutName_ClearAll, Keys.Control | Keys.Shift | Keys.Delete, Named(all, "toolStripMenuItemClearAll"), editor);
            AddManual("GizmoMove", eLang.ShortcutName_GizmoMove, Keys.G, null, editor);
            AddManual("GizmoRotate", eLang.ShortcutName_GizmoRotate, Keys.R, null, editor);
            AddManual("GizmoScale", eLang.ShortcutName_GizmoScale, Keys.V, null, editor);
            AddManual("EditParts", eLang.ShortcutName_EditParts, Keys.Shift | Keys.E, null, editor);

            LoadSaved();
            foreach (ShortcutAction a in actions) Apply(a);
            RaiseChanged();
        }

        /// <summary>Raised after any shortcut changed (Initialize / TrySet / Reset / ResetAll): UI that shows a shortcut hint refreshes itself.</summary>
        public static event Action Changed;

        private static void RaiseChanged()
        {
            if (Changed != null) Changed();
        }

        /// <summary>The current shortcut of an action as text, or "" when it has none (for hints next to controls that are not menu items).</summary>
        public static string HintText(string id)
        {
            ShortcutAction a = Find(id);
            return a == null || a.Current == Keys.None ? "" : ToText(a.Current);
        }

        private static void AddManual(string id, eLang nameKey, Keys keys, ToolStripMenuItem item, string group)
        {
            actions.Add(new ShortcutAction { Id = id, Group = group, Default = keys, Current = keys, Item = item, Manual = true, NameKey = nameKey, UseNameKey = true });
        }

        private static ToolStripMenuItem Named(List<ToolStripMenuItem> all, string name)
        {
            return all.FirstOrDefault(m => m.Name == name);
        }

        private static void Collect(ToolStripItemCollection items, List<ToolStripMenuItem> result)
        {
            foreach (ToolStripItem ti in items)
            {
                ToolStripMenuItem mi = ti as ToolStripMenuItem;
                if (mi == null) continue;
                result.Add(mi);
                if (mi.HasDropDownItems) Collect(mi.DropDownItems, result);
            }
        }

        private static string TopLevelText(ToolStripMenuItem mi)
        {
            ToolStripItem top = mi;
            while (top.OwnerItem != null) top = top.OwnerItem;
            return CleanText(top.Text);
        }

        private static string CleanText(string text)
        {
            return (text ?? "").Replace("&", "");
        }

        // ===== use from MainForm =====

        /// <summary>True when the key event is the current shortcut of a manual action (Keys + modifiers must match exactly).</summary>
        public static bool Is(string id, KeyEventArgs e)
        {
            ShortcutAction a = Find(id);
            return a != null && a.Current != Keys.None && e.KeyData == a.Current;
        }

        /// <summary>Runs the menu item whose shortcut is a bare key (not accepted by WinForms ShortcutKeys). Ignored while typing.</summary>
        public static bool TryRunMenuShortcut(KeyEventArgs e, bool typing)
        {
            if (typing) return false;
            foreach (ShortcutAction a in actions)
            {
                if (a.Manual || a.Item == null || a.Current == Keys.None) continue;
                if (ToolStripManager.IsValidShortcut(a.Current)) continue; // WinForms handles those itself
                if (a.Current != e.KeyData) continue;
                if (!a.Item.Enabled || !a.Item.Available) continue;
                a.Item.PerformClick();
                return true;
            }
            return false;
        }

        // ===== edit =====

        public static bool TrySet(string id, Keys keys, out string error)
        {
            error = null;
            ShortcutAction a = Find(id);
            if (a == null) { error = id; return false; }

            if (keys != Keys.None)
            {
                if (IsReserved(keys))
                {
                    error = string.Format(Lang.GetText(eLang.ShortcutsReservedMessage), ToText(keys));
                    return false;
                }
                ShortcutAction other = actions.FirstOrDefault(x => x != a && x.Current == keys);
                if (other != null)
                {
                    error = string.Format(Lang.GetText(eLang.ShortcutsConflictMessage), ToText(keys), other.Name);
                    return false;
                }
            }

            a.Current = keys;
            Apply(a);
            Save();
            RaiseChanged();
            return true;
        }

        public static void Reset(string id)
        {
            ShortcutAction a = Find(id);
            if (a == null) return;
            // a default that another action took in the meantime stays free for the user to resolve: free it from the other one
            ShortcutAction other = actions.FirstOrDefault(x => x != a && x.Current == a.Default && a.Default != Keys.None);
            if (other != null) { other.Current = Keys.None; Apply(other); }
            a.Current = a.Default;
            Apply(a);
            Save();
            RaiseChanged();
        }

        public static void ResetAll()
        {
            foreach (ShortcutAction a in actions) a.Current = a.Default;
            foreach (ShortcutAction a in actions) Apply(a);
            Save();
            RaiseChanged();
        }

        /// <summary>Keys that can not be used: camera movement, Escape and the system close combination.</summary>
        private static bool IsReserved(Keys k)
        {
            if (k == Keys.W || k == Keys.A || k == Keys.S || k == Keys.D || k == Keys.Space || k == Keys.Escape) return true;
            if (k == (Keys.Alt | Keys.F4)) return true;
            return false;
        }

        private static void Apply(ShortcutAction a)
        {
            if (a.Item == null) return;

            if (a.Manual)
            {
                // handled in MainForm_KeyDown: the menu item only shows the text (no ShortcutKeys, so no double invocation)
                a.Item.ShortcutKeyDisplayString = a.Current == Keys.None ? "" : ToText(a.Current);
                return;
            }

            if (a.Current != Keys.None && ToolStripManager.IsValidShortcut(a.Current))
            {
                a.Item.ShortcutKeys = a.Current;
                a.Item.ShortcutKeyDisplayString = null;
            }
            else
            {
                // none, or a bare key: run from TryRunMenuShortcut, the menu only shows the text
                a.Item.ShortcutKeys = Keys.None;
                a.Item.ShortcutKeyDisplayString = a.Current == Keys.None ? "" : ToText(a.Current);
            }
        }

        // ===== text =====

        public static string ToText(Keys keys)
        {
            if (keys == Keys.None) return Lang.GetText(eLang.ShortcutsNone);
            string s = TypeDescriptor.GetConverter(typeof(Keys)).ConvertToInvariantString(keys);
            s = s.Replace("OemPeriod", ".").Replace("Oemcomma", ",").Replace("OemMinus", "-").Replace("Oemplus", "+")
                 .Replace("Oemtilde", "~").Replace("OemQuestion", "/").Replace("OemPipe", "\\");
            return s.Replace("+", " + ");
        }

        // ===== file =====

        private static void LoadSaved()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                List<ShortcutAction> saved = new List<ShortcutAction>();
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    int value;
                    if (!int.TryParse(line.Substring(eq + 1).Trim(), out value)) continue;
                    ShortcutAction a = Find(line.Substring(0, eq).Trim());
                    if (a == null) continue;
                    a.Current = (Keys)value;
                    saved.Add(a);
                }
                // a new action of the program does not take a key the user already gave to another one
                foreach (ShortcutAction a in actions)
                {
                    if (!saved.Contains(a) && saved.Any(x => x.Current != Keys.None && x.Current == a.Current)) a.Current = Keys.None;
                }
            }
            catch (Exception) { }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                List<string> lines = new List<string>();
                foreach (ShortcutAction a in actions)
                {
                    if (a.Current != a.Default) lines.Add(a.Id + "=" + ((int)a.Current).ToString());
                }
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch (Exception) { }
        }
    }
}
