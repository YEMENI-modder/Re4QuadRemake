using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Options > UI Editor: the order of the file types in Open, Save, Save As, Clear and Load Files (Select Room).
    /// Saved as the names of the menu items. Save All, Clear All and the separators keep their places.
    /// </summary>
    internal static class MenuOrder
    {
        public const string Load = "Load";
        public static readonly string[] Menus = { "Open", "Save", "SaveAs", "Clear", Load };

        // not file types
        private static readonly string[] Fixed = { "All", "Directories", "Converter" };

        private static readonly Dictionary<string, ToolStripItemCollection> registered = new Dictionary<string, ToolStripItemCollection>();
        private static readonly Dictionary<string, string[]> defaults = new Dictionary<string, string[]>();
        // the texts of Load Files: its window is closed, and its items gone, when the page asks for them
        private static List<KeyValuePair<string, string>> loadFiles = new List<KeyValuePair<string, string>>();

        private static ToolStripItem[] Movable(string menu, ToolStripItemCollection items)
        {
            string prefix = "toolStripMenuItem" + menu;
            return items.OfType<ToolStripMenuItem>().Where(i => i.Name.StartsWith(prefix, StringComparison.Ordinal) && !Fixed.Contains(i.Name.Substring(prefix.Length))).ToArray();
        }

        /// <summary>Call it when the menu has every item, it remembers the original order.</summary>
        public static void Register(string menu, ToolStripItemCollection items)
        {
            registered[menu] = items;
            defaults[menu] = Movable(menu, items).Select(i => i.Name).ToArray();
            Apply(menu);
            if (menu != Load) return;
            loadFiles = Movable(menu, items).Select(i => new KeyValuePair<string, string>(i.Name, i.Text)).ToList();
            registered.Remove(menu);
        }

        public static void ApplyAll() { foreach (string menu in registered.Keys.ToArray()) Apply(menu); }

        /// <summary>The visible file types of a menu, name and text, in the order of the list "wanted" (null = the original one).</summary>
        public static List<KeyValuePair<string, string>> Entries(string menu, List<string> wanted)
        {
            if (!defaults.ContainsKey(menu)) return new List<KeyValuePair<string, string>>();
            Dictionary<string, string> texts = menu == Load ? loadFiles.ToDictionary(i => i.Key, i => i.Value)
                : Movable(menu, registered[menu]).Where(i => i.Available).ToDictionary(i => i.Name, i => i.Text);
            return Sorted(menu, wanted).Where(texts.ContainsKey).Select(n => new KeyValuePair<string, string>(n, texts[n])).ToList();
        }

        /// <summary>A type that the saved order does not know (new, or hidden) stays behind the one it follows in the original order.</summary>
        private static List<string> Sorted(string menu, List<string> wanted)
        {
            string[] original = defaults[menu];
            if (wanted == null) return original.ToList();
            List<string> result = wanted.Where(original.Contains).Distinct().ToList();
            for (int i = 0; i < original.Length; i++)
                if (!result.Contains(original[i])) result.Insert(i == 0 ? 0 : result.IndexOf(original[i - 1]) + 1, original[i]);
            return result;
        }

        private static void Apply(string menu)
        {
            ToolStripItemCollection items = registered[menu];
            List<string> wanted = null;
            Globals.BackupConfigs?.MenuOrder?.TryGetValue(menu, out wanted);

            ToolStripItem[] all = items.Cast<ToolStripItem>().ToArray();
            Dictionary<string, ToolStripItem> byName = Movable(menu, items).ToDictionary(i => i.Name);
            var next = new Queue<ToolStripItem>(Sorted(menu, wanted).Select(n => byName[n]));
            ToolStripItem[] sorted = all.Select(i => byName.ContainsKey(i.Name ?? "") ? next.Dequeue() : i).ToArray();
            if (sorted.SequenceEqual(all)) return;
            items.Clear();
            items.AddRange(sorted);
        }
    }
}
