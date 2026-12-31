using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Controls
{
    /// <summary>Scroll position of a PropertyGrid, in rows. The control has no public member for it.</summary>
    internal static class PropertyGridScroll
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        internal static Control View(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                Control view = c.GetType().Name == "PropertyGridView" ? c : View(c);
                if (view != null) return view;
            }
            return null;
        }

        // Mono has other names inside: its scroll bar counts the rows
        private static ScrollBar Bar(Control view) { return view.GetType().GetField("vbar", Any)?.GetValue(view) as ScrollBar; }

        public static int Get(PropertyGrid grid)
        {
            try
            {
                Control view = View(grid);
                if (view == null) return 0;
                MethodInfo get = view.GetType().GetMethod("GetScrollOffset", Any, null, Type.EmptyTypes, null);
                if (get != null) return (int)get.Invoke(view, null);
                return Bar(view)?.Value ?? 0;
            }
            catch (Exception) { return 0; }
        }

        public static void Set(PropertyGrid grid, int offset)
        {
            try
            {
                Control view = View(grid);
                if (view == null) return;
                MethodInfo set = view.GetType().GetMethod("SetScrollOffset", Any, null, new[] { typeof(int) }, null);
                if (set != null) { set.Invoke(view, new object[] { offset }); return; }
                ScrollBar bar = Bar(view);
                if (bar != null) bar.Value = Math.Max(bar.Minimum, Math.Min(offset, Math.Max(bar.Minimum, bar.Maximum - bar.LargeChange + 1)));
            }
            catch (Exception) { } // the list then starts at the top, as before
        }
    }
}
