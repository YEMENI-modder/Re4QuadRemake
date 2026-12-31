using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Provides Dark Mode support for Windows Forms controls.
    /// Automatically applies on macOS/Linux via cross-platform styling.
    /// </summary>
    public static class DarkMode
    {
        // Colors darkened across the board per user request - roughly half the previous
        // brightness on every surface (Back/Panel/Menu/TreeView/Button all dropped), so Dark
        // Mode reads noticeably deeper/darker instead of the previous mid-gray look.
        public static Color BackColor { get { return Shade(16); } }
        public static readonly Color ForeColor       = Color.FromArgb(220, 220, 220);
        public static Color PanelColor { get { return Shade(22); } }
        public static Color MenuColor { get { return Shade(18); } }
        public static Color MenuItemColor { get { return Shade(28); } }
        public static Color BorderColor { get { return Shade(50); } }
        /// <summary>Selected rows, switches, marks.</summary>
        public static Color AccentColor { get { return Globals.PinkTheme ? Color.FromArgb(224, 48, 132) : Color.FromArgb(0x2E, 0x8B, 0xFF); } }
        /// <summary>The accent as a text color.</summary>
        public static Color AccentText { get { return Globals.PinkTheme ? Color.FromArgb(255, 158, 206) : AccentColor; } }

        /// <summary>A grey of the dark theme (0 to 120), as it is or as its pink in the pink theme.</summary>
        public static Color Shade(int grey)
        {
            if (!Globals.PinkTheme) return Color.FromArgb(grey, grey, grey);
            return Color.FromArgb(Math.Min(255, 84 + grey * 3 / 2), Math.Min(255, 18 + grey), Math.Min(255, 48 + grey * 5 / 4));
        }
        /// <summary>The sky each theme comes with: 0 dark, 1 light, 2 pink (the order of the theme list).</summary>
        private static readonly Color[] themeSky = { Color.FromArgb(22, 22, 22), Color.FromArgb(205, 210, 216), Color.FromArgb(117, 40, 75) };

        /// <summary>The sky after a change to this theme. A color the user picked stays.</summary>
        public static Color SkyFor(int theme, Color current)
        {
            return theme >= 0 && Array.Exists(themeSky, c => c.ToArgb() == current.ToArgb()) ? themeSky[theme] : current;
        }

        public static Color ButtonBack { get { return Shade(30); } }
        public static readonly Color ButtonFore      = Color.FromArgb(220, 220, 220);
        public static Color TreeViewBack { get { return Globals.PinkTheme ? Color.FromArgb(58, 12, 36) : Shade(12); } }
        public static Color PropertyBack { get { return Globals.PinkTheme ? Color.FromArgb(66, 14, 41) : Shade(14); } }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        // Native scrollbar theming: TreeView/ListBox/PropertyGrid/DataGridView draw
        // their scrollbar via the OS common-control painter, which plain WinForms
        // color properties never reach. AllowDarkModeForWindow (uxtheme.dll ordinal
        // 133, undocumented but stable on supported Windows 10/11 builds) opts the
        // HWND into the OS's own dark common-control rendering, then SetWindowTheme
        // picks the dark theme class - this is what actually produces a dark
        // scrollbar instead of the default light one. Kept separate from
        // ApplyToControl/ApplyLightToControl below since it operates on native HWNDs
        // (with a lazily-created child rescan), not managed Control properties.
        private static readonly System.Collections.Generic.HashSet<IntPtr> _nativeThemedHandles
            = new System.Collections.Generic.HashSet<IntPtr>();

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, IntPtr lpProcName);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate bool AllowDarkModeForWindowDelegate(IntPtr hwnd, bool allow);

        // SetPreferredAppMode (ordinal 135, stable since Windows 10 1903/18362 - see
        // ysc3839/win32-darkmode's DarkMode.h) is the real switch: AllowDarkModeForWindow
        // only has any effect on a process that has already called this once. Missing this
        // call is why native dark scrollbars never actually appeared even on real Windows,
        // not just under Wine/Winlator - every AllowDarkModeForWindow(hwnd, true) below was
        // being made against a process still in PreferredAppMode.Default.
        private enum PreferredAppMode { Default = 0, AllowDark = 1, ForceDark = 2, ForceLight = 3 }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetPreferredAppModeDelegate(PreferredAppMode mode);

        private static bool _preferredAppModeSet;

        /// <summary>
        /// Calls SetPreferredAppMode(ForceDark) once per process. Safe to call repeatedly -
        /// only does the actual P/Invoke lookup and call the first time. Must happen before
        /// the first AllowDarkModeForWindow call for that call to have any effect at all.
        /// </summary>
        private static void EnsurePreferredAppModeSet()
        {
            if (_preferredAppModeSet)
                return;
            _preferredAppModeSet = true; // set first so a failed attempt below isn't retried every call
            try
            {
                IntPtr hUxTheme = LoadLibrary("uxtheme.dll");
                if (hUxTheme == IntPtr.Zero) return;

                IntPtr proc = GetProcAddress(hUxTheme, (IntPtr)135);
                if (proc == IntPtr.Zero) return;

                var fn = (SetPreferredAppModeDelegate)Marshal.GetDelegateForFunctionPointer(proc, typeof(SetPreferredAppModeDelegate));
                fn(PreferredAppMode.ForceDark);
            }
            catch { /* Undocumented API - if it's missing or fails on some build, controls simply keep the light scrollbar instead of crashing. */ }
        }

        private delegate bool EnumChildProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr hWndParent, EnumChildProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private const int WM_THEMECHANGED = 0x031A;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;

        /// <summary>
        /// Forces the HWND to re-evaluate its non-client area (which is where the native
        /// scrollbar lives) after SetWindowTheme. WM_THEMECHANGED alone wasn't enough for
        /// TreeView's scrollbar to actually repaint with the new theme class in testing -
        /// SWP_FRAMECHANGED via a no-op SetWindowPos is what forces the repaint.
        /// </summary>
        private static void SendThemeChanged(IntPtr hwnd)
        {
            try
            {
                SendMessage(hwnd, WM_THEMECHANGED, IntPtr.Zero, IntPtr.Zero);
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            }
            catch { }
        }

        private static bool AllowDarkModeForWindow(IntPtr hwnd, bool allow)
        {
            if (allow)
                EnsurePreferredAppModeSet();
            try
            {
                IntPtr hUxTheme = LoadLibrary("uxtheme.dll");
                if (hUxTheme == IntPtr.Zero) return false;

                IntPtr proc = GetProcAddress(hUxTheme, (IntPtr)133);
                if (proc == IntPtr.Zero) return false;

                var fn = (AllowDarkModeForWindowDelegate)Marshal.GetDelegateForFunctionPointer(proc, typeof(AllowDarkModeForWindowDelegate));
                return fn(hwnd, allow);
            }
            catch { return false; }
        }

        /// <summary>
        /// Re-applies the native dark/light scrollbar theme to a single control.
        /// Exposed for callers that need a retry once a control's internal
        /// scrollable child (e.g. PropertyGrid's PropertyGridView) is guaranteed to
        /// exist, which can be later than the constructor's first Apply pass.
        /// </summary>
        public static void RefreshNativeScrollbar(Control control)
        {
            if (control == null || control.IsDisposed || !control.IsHandleCreated)
                return;
            if (Globals.DarkMode)
                ApplyDarkNativeTheme(control);
            else
                RevertNativeToLight(control);
        }

        private static void NativeHandleDestroyed(object sender, EventArgs e)
        {
            if (sender is Control c && c.IsHandleCreated)
                _nativeThemedHandles.Remove(c.Handle);
        }

        /// <summary>
        /// Applies the OS dark common-control theme (dark native scrollbar included) to a
        /// control and, unconditionally, to every native child HWND underneath it too - this
        /// is what actually reaches a TreeView/ListBox's own lazily-created scrollbar child
        /// window, which SetWindowTheme on the control's own handle alone does not touch.
        /// Applies to TreeView/ListBox/CheckedListBox/PropertyGrid/DataGridView/
        /// ComboBox/TextBoxBase, and any ScrollableControl with AutoScroll enabled.
        /// </summary>
        private static void ApplyDarkNativeTheme(Control control)
        {
            if (control == null)
                return;
            bool isKnownScrollable = control is TreeView || control is ListBox ||
                control is CheckedListBox || control is PropertyGrid || control is DataGridView ||
                control is ComboBox || control is TextBoxBase || control is ListView;
            bool isAutoScrollPanel = (control is ScrollableControl sc) && sc.AutoScroll;
            if (!isKnownScrollable && !isAutoScrollPanel)
                return;
            if (!control.IsHandleCreated)
            {
                // Forms are themed in their constructor, long before their controls get an HWND (it is created when the form
                // is shown). Without this hook the TreeView / ListBox / Options panels never got the dark scrollbar: only the
                // PropertyGrid worked, because it already re-themes itself on HandleCreated.
                control.HandleCreated -= NativeThemeHandleCreated;
                control.HandleCreated += NativeThemeHandleCreated;
                return;
            }
            control.HandleDestroyed -= NativeHandleDestroyed;
            control.HandleDestroyed += NativeHandleDestroyed;

            bool alreadyThemed = !_nativeThemedHandles.Add(control.Handle);
            try
            {
                if (!alreadyThemed)
                {
                    AllowDarkModeForWindow(control.Handle, true);
                    // TreeView ignores the dark ScrollBar part of DarkMode_Explorer on
                    // several Windows 10/11 builds and keeps a white strip.
                    // DarkMode_ItemsView is the class that supplies the dark ScrollBar
                    // part for item-view controls, so it is preferred for TreeView.
                    // Same class for every control, TreeView included: "DarkMode_Explorer" is the one that gives the
                    // non-client scrollbar its dark part (it is what already worked for the PropertyGrid).
                    int hr = SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
                    if (hr != 0)
                        SetWindowTheme(control.Handle, "Explorer", null);
                }

                // Always re-scan child HWNDs so a native scrollbar that WinForms created
                // lazily (TreeView/ListBox's own scrollbar child HWND, PropertyGrid's
                // internal scrollable grid, etc.) still receives the dark theme - this
                // used to be gated to PropertyGrid/AutoScroll panels only, which is why
                // TreeView's scrollbar never actually changed: SetWindowTheme on the
                // TreeView's own HWND never reaches its separate scrollbar child HWND.
                ThemeAllChildWindows(control.Handle);
                SendThemeChanged(control.Handle);

                control.Invalidate(true);
            }
            catch { }
        }

        private static void NativeThemeHandleCreated(object sender, EventArgs e)
        {
            Control control = sender as Control;
            if (control == null) return;
            control.HandleCreated -= NativeThemeHandleCreated;
            if (Globals.DarkMode)
                ApplyDarkNativeTheme(control);
        }

        private static void ThemeAllChildWindows(IntPtr parent)
        {
            if (parent == IntPtr.Zero) return;
            try
            {
                EnumChildWindows(parent, (hwnd, lParam) =>
                {
                    try
                    {
                        AllowDarkModeForWindow(hwnd, true);
                        int hr = SetWindowTheme(hwnd, "Explorer", null);
                        if (hr != 0)
                            SetWindowTheme(hwnd, "DarkMode_Explorer", null);
                        SendMessage(hwnd, WM_THEMECHANGED, IntPtr.Zero, IntPtr.Zero);
                    }
                    catch { }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
        }

        /// <summary>
        /// Restores the stock Windows light common-control theme on an HWND that was
        /// previously opted into Dark Mode, so switching back to Light Mode at
        /// runtime doesn't leave a dark scrollbar behind.
        /// </summary>
        private static void RevertNativeToLight(Control control)
        {
            if (control == null || !control.IsHandleCreated)
                return;
            bool isKnownScrollable = control is TreeView || control is ListBox ||
                control is CheckedListBox || control is PropertyGrid || control is DataGridView ||
                control is ComboBox || control is TextBoxBase || control is ListView;
            bool isAutoScrollPanel = (control is ScrollableControl sc) && sc.AutoScroll;
            if (!isKnownScrollable && !isAutoScrollPanel)
                return;
            try
            {
                _nativeThemedHandles.Remove(control.Handle);
                AllowDarkModeForWindow(control.Handle, false);
                SetWindowTheme(control.Handle, "Explorer", null);
                RevertChildWindowsToLight(control.Handle);
                SendThemeChanged(control.Handle);
                control.Invalidate(true);
            }
            catch { }
        }

        private static void RevertChildWindowsToLight(IntPtr parent)
        {
            if (parent == IntPtr.Zero) return;
            try
            {
                EnumChildWindows(parent, (hwnd, lParam) =>
                {
                    try
                    {
                        AllowDarkModeForWindow(hwnd, false);
                        SetWindowTheme(hwnd, "Explorer", null);
                    }
                    catch { }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
        }

        // Windows ComboBox draws its dropdown list as a separate native popup that
        // BackColor/ForeColor never reaches - only OwnerDrawFixed + a DrawItem handler
        // actually repaints each row, which is the only way to theme it (same
        // limitation that makes the raw scrollbar untouchable by plain color
        // properties). ConditionalWeakTable tracks the previously-attached handler per
        // combo so re-applying (e.g. Dark -> Light at runtime via Options) replaces it
        // instead of stacking duplicate handlers, without holding a strong reference
        // that would keep disposed combo boxes alive.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox, HandlerBox> _comboDrawHandlers
            = new System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox, HandlerBox>();
        private class HandlerBox { public DrawItemEventHandler Handler; }

        private static void StyleComboBoxDropDown(ComboBox cb, bool dark)
        {
            var box = _comboDrawHandlers.GetOrCreateValue(cb);
            if (box.Handler != null)
                cb.DrawItem -= box.Handler;

            cb.DrawMode = DrawMode.OwnerDrawFixed;

            Color back = dark ? Shade(20) : SystemColors.Window;
            Color fore = dark ? ForeColor : SystemColors.ControlText;
            Color selBack = dark ? AccentColor : SystemColors.Highlight;
            Color selFore = dark ? Color.Black : SystemColors.HighlightText;

            DrawItemEventHandler handler = (s, e) =>
            {
                if (e.Index < 0) return;
                bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                using (var brush = new SolidBrush(selected ? selBack : back))
                    e.Graphics.FillRectangle(brush, e.Bounds);
                string text = cb.Items[e.Index]?.ToString() ?? "";
                TextRenderer.DrawText(e.Graphics, text, cb.Font, e.Bounds, selected ? selFore : fore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            };

            cb.DrawItem += handler;
            box.Handler = handler;
            cb.Invalidate(); // the closed box keeps the old colors until then
        }

        public static void EnableDarkTitleBar(Form form)
        {
            try { int d = 1; DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref d, sizeof(int)); }
            catch { }
            ApplyWindowChrome(form, dark: true);
        }

        public static void DisableDarkTitleBar(Form form)
        {
            try { int d = 0; DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref d, sizeof(int)); }
            catch { }
            ApplyWindowChrome(form, dark: false);
        }

        private static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

        /// <summary>
        /// Colors the actual window chrome (title bar caption/border/text) via DWM
        /// attributes, instead of only flipping the immersive-dark-mode flag - on
        /// Windows 11 that flag alone still leaves the system's default dark grey
        /// chrome rather than this project's own palette. Also requests rounded
        /// window corners (Windows 11 only; silently ignored elsewhere).
        /// DWMWA_CAPTION_COLOR=35, DWMWA_BORDER_COLOR=34, DWMWA_TEXT_COLOR=36,
        /// DWMWA_WINDOW_CORNER_PREFERENCE=33 (DWMWCP_ROUND=2).
        /// </summary>
        private static void ApplyWindowChrome(Form form, bool dark)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                int caption = ToColorRef(dark ? MenuColor : SystemColors.Control);
                int border = ToColorRef(dark ? BorderColor : SystemColors.ControlDark);
                int text = ToColorRef(dark ? ForeColor : SystemColors.ControlText);
                DwmSetWindowAttribute(form.Handle, 35, ref caption, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 34, ref border, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 36, ref text, sizeof(int));

                int preference = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(form.Handle, 33, ref preference, sizeof(int));
            }
            catch { /* DWM attributes are optional on older Windows. */ }
        }

        /// <summary>
        /// Colors a ContextMenuStrip and its ToolStripMenuItem children. ContextMenuStrip
        /// is never a member of any Form's Controls collection (it's shown manually via
        /// .Show(anchor, point), not docked/added like a normal control), so the regular
        /// Apply/ApplyLight walk over form.Controls never reaches it - callers must invoke
        /// this explicitly for each ContextMenuStrip they own.
        /// </summary>
        public static void ApplyToContextMenuStrip(ContextMenuStrip menu, bool dark)
        {
            menu.BackColor = dark ? MenuColor : SystemColors.Control;
            menu.ForeColor = dark ? ForeColor : SystemColors.ControlText;
            menu.Renderer = dark ? new DarkMenuRenderer() : new ToolStripProfessionalRenderer();

            foreach (ToolStripItem item in menu.Items)
            {
                item.BackColor = dark ? MenuItemColor : SystemColors.Control;
                item.ForeColor = dark ? ForeColor : SystemColors.ControlText;
            }
        }

        public static void ApplyLight(Form form)
        {
            DisableDarkTitleBar(form);
            ApplyLightToControl(form);
            foreach (Control ctrl in GetAllControls(form))
                ApplyLightToControl(ctrl);
            ArabicFont.ApplyToControl(form);
        }

        /// <summary>
        /// Works around a Mono/Wine (Winlator) bug where PropertyGrid.ViewForeColor only
        /// repaints the value column, leaving property NAME labels stuck at the OS default text
        /// color (usually black) even under Dark Mode — on real .NET, ViewForeColor covers both.
        /// PropertyGridView (the internal control that actually draws the rows) is a normal
        /// child Control under both .NET and Mono, so it's reachable and colorable through the
        /// public Controls collection — no private reflection needed, just a recursive walk.
        /// </summary>
        private static void ForcePropertyGridLabelColor(PropertyGrid pg, Color color)
        {
            foreach (Control child in GetAllControls(pg))
            {
                try
                {
                    child.ForeColor = color;
                }
                catch (Exception)
                {
                }
            }
        }

        /// <summary>
        /// Sets a named Color property via reflection if it exists on the control's
        /// type. Used for PropertyGridView's internal-only color properties
        /// (CategoryBackColor, CommandsBackColor, HelpBorderColor, etc.) which are
        /// not exposed on the public PropertyGrid API and so cannot be reached any
        /// other way; different .NET Framework builds expose different subsets, so
        /// this fails silently when a given property does not exist.
        /// </summary>
        private static void TrySetColorProperty(Control control, string propertyName, Color value)
        {
            try
            {
                var property = control.GetType().GetProperty(
                    propertyName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (property != null && property.CanWrite && property.PropertyType == typeof(Color))
                    property.SetValue(control, value, null);
            }
            catch { }
        }

        /// <summary>
        /// Sets internal-only PropertyGridView color properties (category/commands/
        /// help surfaces) that WinForms otherwise paints a different grey than the
        /// rest of the grid, breaking the single-surface Dark Mode look.
        /// </summary>
        private static void ApplyPropertyGridInternalColors(PropertyGrid pg, bool dark)
        {
            Color back = dark ? PropertyBack : SystemColors.Window;
            Color fore = dark ? Color.White : SystemColors.ControlText;
            Color borderCol = dark ? BorderColor : SystemColors.ControlDark;
            foreach (Control child in GetAllControls(pg))
            {
                if (child.GetType().Name.IndexOf("PropertyGridView", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                TrySetColorProperty(child, "CategoryBackColor", back);
                TrySetColorProperty(child, "CategoryForeColor", dark ? AccentText : SystemColors.ControlText);
                TrySetColorProperty(child, "CommandsBackColor", back);
                TrySetColorProperty(child, "CommandsForeColor", fore);
                TrySetColorProperty(child, "HelpBackColor", dark ? Shade(35) : SystemColors.Control);
                TrySetColorProperty(child, "HelpForeColor", fore);
                TrySetColorProperty(child, "ViewBorderColor", borderCol);
                TrySetColorProperty(child, "CategorySplitterColor", borderCol);
                TrySetColorProperty(child, "HelpBorderColor", borderCol);
                TrySetColorProperty(child, "CommandsBorderColor", borderCol);
                TrySetColorProperty(child, "DisabledItemForeColor", fore);
                ThemePropertyGridDropDown(child, dark);
            }
        }

        /// <summary>
        /// GridComboBox (and every property whose TypeConverter offers standard values) opens PropertyGridView's own
        /// dropdown: a ListBox (GridViewListBox) inside a small borderless Form (DropDownHolder). PropertyGridView creates
        /// both itself and they are not children of the PropertyGrid, so the walk over Controls never reached them and the
        /// list stayed white (with a light scrollbar) in Dark Mode. They are reached by reflection, the same way the
        /// internal colors above are; if a .NET build names them differently this fails silently.
        /// </summary>
        private static void ThemePropertyGridDropDown(Control gridView, bool dark)
        {
            try
            {
                ListBox list = GetPropertyGridViewMember(gridView, "DropDownListBox", "listBox") as ListBox;
                if (list != null)
                {
                    list.BackColor = dark ? Shade(20) : SystemColors.Window;
                    list.ForeColor = dark ? ForeColor : SystemColors.ControlText;
                    if (dark) ApplyDarkNativeTheme(list);
                    else RevertNativeToLight(list);
                }

                Control holder = GetPropertyGridViewMember(gridView, "DropDownHolder", "dropDownHolder") as Control;
                if (holder != null)
                {
                    holder.BackColor = dark ? BorderColor : SystemColors.Control;
                }
            }
            catch { }
        }

        private static object GetPropertyGridViewMember(Control gridView, string propertyName, string fieldName)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                PropertyInfo property = gridView.GetType().GetProperty(propertyName, all);
                if (property != null && property.CanRead && property.GetIndexParameters().Length == 0)
                {
                    object value = property.GetValue(gridView, null);
                    if (value != null) return value;
                }
            }
            catch { }
            try
            {
                FieldInfo field = gridView.GetType().GetField(fieldName, all);
                if (field != null) return field.GetValue(gridView);
            }
            catch { }
            return null;
        }

        // XGroupBox (PowerLib.WinForms) only builds its title-text brush once, in its
        // constructor, from whatever ForeColor was at that moment - it has no ForeColor
        // override/ForeColorChanged hook to rebuild it later. Setting ForeColor after
        // construction (as ApplyToControl/ApplyLightToControl do below) changes the
        // property but the title keeps painting with the old brush/color. This reaches
        // into the private "_brsTitle" field via reflection and rebuilds it to match the
        // ForeColor we just set, which is the only way to actually re-color the title text
        // without modifying the (external, reference-only) library source itself.
        private static readonly FieldInfo XGroupBoxTitleBrushField =
            typeof(PowerLib.WinForms.Controls.XGroupBox).GetField("_brsTitle", BindingFlags.NonPublic | BindingFlags.Instance);

        private static void RefreshXGroupBoxTitleBrush(PowerLib.WinForms.Controls.XGroupBox gb)
        {
            if (XGroupBoxTitleBrushField == null) return; // field renamed/removed in a future library version - fail silently
            XGroupBoxTitleBrushField.SetValue(gb, new SolidBrush(gb.ForeColor));
            gb.Refresh();
        }

        private static void ApplyLightToControl(Control ctrl)
        {
            if (ctrl.Name == "panelSkyColor") return; // it shows the chosen color, and OK saves what it shows
            ctrl.BackColor = SystemColors.Control;
            ctrl.ForeColor = SystemColors.ControlText;
            if (ctrl is MenuStrip ms) { ms.BackColor = SystemColors.Control; ms.ForeColor = SystemColors.ControlText; ms.Renderer = new ToolStripProfessionalRenderer(); }
            else if (ctrl is ToolStrip tsLight) { tsLight.BackColor = SystemColors.Control; tsLight.ForeColor = SystemColors.ControlText; tsLight.Renderer = new ToolStripProfessionalRenderer(); }
            else if (ctrl is TreeView tv) { tv.BackColor = SystemColors.Window; tv.ForeColor = SystemColors.ControlText; RefreshNativeScrollbar(tv); }
            else if (ctrl is PropertyGrid pg) { pg.BackColor = SystemColors.Window; pg.ViewBackColor = SystemColors.Window; pg.ViewForeColor = SystemColors.ControlText; pg.LineColor = SystemColors.ControlDark; pg.CategoryForeColor = SystemColors.ControlText; pg.HelpBackColor = SystemColors.Control; pg.HelpForeColor = SystemColors.ControlText; ApplyPropertyGridInternalColors(pg, dark: false); HookDarkModeDynamicChildren(pg); }
            else if (ctrl is Button btn) { btn.BackColor = SystemColors.Control; btn.ForeColor = SystemColors.ControlText; btn.FlatStyle = FlatStyle.Standard; }
            else if (ctrl is PowerLib.WinForms.Controls.XButton xbtnLight)
            {
                // XButton doesn't paint from BackColor at all - its background is a
                // gradient driven by StartColor/EndColor (see DrawBackgroundAndBorder in
                // the library), and hover/press shades are derived automatically from
                // those two via GetLighterColor, so setting just these two is enough to
                // cover every visual state. ForeColor does work normally (used directly
                // by _textBrush), same as a regular Button.
                xbtnLight.StartColor = SystemColors.Control;
                xbtnLight.EndColor = SystemColors.Control;
                xbtnLight.ForeColor = SystemColors.ControlText;
                xbtnLight.BorderColor = SystemColors.ControlDark;
            }
            else if (ctrl is TextBox tb) { tb.BackColor = SystemColors.Window; tb.ForeColor = SystemColors.ControlText; }
            else if (ctrl is ComboBox cb) { cb.BackColor = SystemColors.Window; cb.ForeColor = SystemColors.ControlText; StyleComboBoxDropDown(cb, dark: false); }
            else if (ctrl is ListBox lb) { lb.BackColor = SystemColors.Window; lb.ForeColor = SystemColors.ControlText; RefreshNativeScrollbar(lb); }
            else if (ctrl is Label lblLight) { lblLight.BackColor = lblLight.Parent != null ? lblLight.Parent.BackColor : SystemColors.Control; lblLight.ForeColor = SystemColors.ControlText; }
            else if (ctrl is TabPage tpLight) { tpLight.BackColor = SystemColors.Control; tpLight.ForeColor = SystemColors.ControlText; }
            else if (ctrl is TabControl tcLight) { tcLight.BackColor = SystemColors.Control; tcLight.ForeColor = SystemColors.ControlText; }
            else if (ctrl is Panel pnlLight && pnlLight.Name == "panelFooterSeparator") { pnlLight.BackColor = SystemColors.ControlDark; }
            else if (ctrl is Panel pnlPageLight && (pnlPageLight.Name == "panelPages" || pnlPageLight.Name.StartsWith("tabPage"))) { pnlPageLight.BackColor = SystemColors.Control; pnlPageLight.ForeColor = SystemColors.ControlText; }
            else if (ctrl is ReaLTaiizor.Controls.HopeCheckBox hopeCb) { hopeCb.BackColor = hopeCb.Parent != null ? hopeCb.Parent.BackColor : PanelColor; hopeCb.ForeColor = SystemColors.ControlText; }
            else if (ctrl is PowerLib.WinForms.Controls.XGroupBox xgbLight)
            {
                // XGroupBox paints its border/title from BorderColor (not the inherited
                // BackColor - the box itself has no filled background, it just draws an
                // outline + title), so BorderColor/ForeColor/TitleMarkColor must be set
                // explicitly here or it stays on its Light-gray/cyan defaults regardless
                // of theme. BorderWidth defaults to 0 (invisible border) so it's set here
                // too, otherwise the box would show no outline at all.
                xgbLight.BorderColor = SystemColors.ControlDark;
                xgbLight.BorderWidth = 1;
                xgbLight.ForeColor = SystemColors.ControlText;
                xgbLight.TitleMarkColor = SystemColors.Highlight;
                RefreshXGroupBoxTitleBrush(xgbLight);
            }
            else if (ctrl is Re4QuadExtremeEditor.src.Controls.XToggle xToggleLight)
            {
                // XToggle paints from TrackColorOff/TrackColorOn/ThumbColor/TrackBorderColor
                // (its own properties, not the inherited BackColor/ForeColor) - same reason
                // HopeToggle needed its own branch here before XToggle replaced it project-wide.
                xToggleLight.TrackColorOff = SystemColors.ControlDark;
                xToggleLight.TrackColorOn = SystemColors.Highlight;
                xToggleLight.ThumbColor = Color.White;
                xToggleLight.TrackBorderColor = Color.Empty;
            }
            else if (ctrl is PowerLib.WinForms.Controls.XRadioButton xrbLight)
            {
                // XRadioButton has real OnForeColorChanged/OnBackColorChanged overrides
                // that rebuild its cached brushes (unlike XGroupBox), so plain assignment
                // is enough - no reflection workaround needed here.
                xrbLight.BackColor = SystemColors.Control;
                xrbLight.ForeColor = SystemColors.ControlText;
                xrbLight.OuterCircleColor = SystemColors.ControlText;
            }
            else if (ctrl is CheckBox) { ctrl.BackColor = Color.Transparent; ctrl.ForeColor = SystemColors.ControlText; }
            else if (ctrl is NumericUpDown nud) { nud.BackColor = SystemColors.Window; nud.ForeColor = SystemColors.ControlText; }
            else if (ctrl is UserControl ucLight) { ucLight.BackColor = SystemColors.Control; ucLight.ForeColor = SystemColors.ControlText; }
            RevertNativeToLight(ctrl);
        }

        public static void Apply(Form form)
        {
            EnableDarkTitleBar(form);
            ApplyToControl(form);
            foreach (Control ctrl in GetAllControls(form))
                ApplyToControl(ctrl);
            ArabicFont.ApplyToControl(form);
        }

        private static void ApplyToControl(Control ctrl)
        {
            if (ctrl.Name == "panelSkyColor") return; // it shows the chosen color, and OK saves what it shows
            ctrl.BackColor = BackColor;
            ctrl.ForeColor = ForeColor;
            if (ctrl is MenuStrip ms) { ms.BackColor = Shade(20); ms.ForeColor = ForeColor; ms.Renderer = new DarkMenuRenderer(); }
            else if (ctrl is ToolStrip tsDark) { tsDark.BackColor = Shade(20); tsDark.ForeColor = ForeColor; tsDark.Renderer = new DarkMenuRenderer(); }
            else if (ctrl is Panel pnlDark && pnlDark.Name == "panelFooterSeparator") { pnlDark.BackColor = BorderColor; }
            // OptionsForm's section pages (plain Panels now, were TabPages): same surface as the form itself
            // so they read as one continuous area next to listBoxSections.
            else if (ctrl is Panel pnlPageDark && (pnlPageDark.Name == "panelPages" || pnlPageDark.Name.StartsWith("tabPage"))) { pnlPageDark.BackColor = BackColor; pnlPageDark.ForeColor = ForeColor; }
            else if (ctrl is Panel) ctrl.BackColor = PanelColor;
            else if (ctrl is SplitContainer sc) { sc.BackColor = PanelColor; sc.Panel1.BackColor = PanelColor; sc.Panel2.BackColor = PanelColor; }
            else if (ctrl is TreeView tv) { tv.BackColor = TreeViewBack; tv.ForeColor = ForeColor; RefreshNativeScrollbar(tv); }
            else if (ctrl is PropertyGrid pg) { pg.BackColor = PropertyBack; pg.ForeColor = Color.White; pg.ViewBackColor = PropertyBack; pg.ViewForeColor = Color.White; pg.LineColor = BorderColor; pg.CategoryForeColor = AccentText; pg.HelpBackColor = Shade(35); pg.HelpForeColor = Color.White; pg.DisabledItemForeColor = Color.White; ForcePropertyGridLabelColor(pg, Color.White); ApplyPropertyGridInternalColors(pg, dark: true); HookDarkModeDynamicChildren(pg); }
            else if (ctrl is Button btn) { btn.BackColor = ButtonBack; btn.ForeColor = ButtonFore; btn.FlatStyle = FlatStyle.Flat; btn.FlatAppearance.BorderColor = BorderColor; }
            else if (ctrl is PowerLib.WinForms.Controls.XButton xbtnDark)
            {
                // Same reasoning as the Light-mode branch above: StartColor/EndColor are
                // what XButton actually paints from, not BackColor. Matched to BackColor
                // (instead of pure black) so the button blends into the surrounding
                // form/panel background for a consistent theme.
                xbtnDark.StartColor = BackColor;
                xbtnDark.EndColor = BackColor;
                xbtnDark.ForeColor = Color.White;
                xbtnDark.BorderColor = BorderColor;
            }
            else if (ctrl is TextBox tb) { tb.BackColor = Shade(25); tb.ForeColor = ForeColor; }
            else if (ctrl is ComboBox cb) { cb.BackColor = Shade(20); cb.ForeColor = ForeColor; StyleComboBoxDropDown(cb, dark: true); }
            else if (ctrl is ListBox lb) { lb.BackColor = Shade(20); lb.ForeColor = ForeColor; RefreshNativeScrollbar(lb); }
            else if (ctrl is Label lblDark) { lblDark.BackColor = lblDark.Parent != null ? lblDark.Parent.BackColor : PanelColor; lblDark.ForeColor = ForeColor; }
            // TabPage now matches the form's own BackColor instead of a lighter
            // Shade(25): that shade used to stand out noticeably next to
            // listBoxSections (OptionsForm's right-hand section picker, themed to BackColor
            // directly) and the rest of a dark-mode form, which is the inconsistency
            // reported by YEMENI - the tab content and its neighboring list now read as one
            // continuous surface.
            else if (ctrl is TabPage tpDark) { tpDark.BackColor = BackColor; tpDark.ForeColor = ForeColor; }
            else if (ctrl is TabControl tcDark) { tcDark.BackColor = BackColor; tcDark.ForeColor = ForeColor; }
            else if (ctrl is ReaLTaiizor.Controls.HopeCheckBox hopeCbDark) { hopeCbDark.BackColor = hopeCbDark.Parent != null ? hopeCbDark.Parent.BackColor : PanelColor; hopeCbDark.ForeColor = ForeColor; }
            else if (ctrl is PowerLib.WinForms.Controls.XGroupBox xgbDark)
            {
                // Same reasoning as the Light-mode branch above: BorderColor/ForeColor/
                // TitleMarkColor are what XGroupBox actually paints from. AccentColor
                // reused for TitleMarkColor so the small title-mark bar matches the same
                // accent used elsewhere in Dark Mode (active tree node, active wizard
                // step, etc).
                xgbDark.BorderColor = BorderColor;
                xgbDark.BorderWidth = 1;
                xgbDark.ForeColor = ForeColor;
                xgbDark.TitleMarkColor = AccentColor;
                RefreshXGroupBoxTitleBrush(xgbDark);
            }
            else if (ctrl is Re4QuadExtremeEditor.src.Controls.XToggle xToggleDark)
            {
                xToggleDark.TrackColorOff = BorderColor;
                xToggleDark.TrackColorOn = AccentColor;
                xToggleDark.ThumbColor = Color.White;
                xToggleDark.TrackBorderColor = Color.Empty;
            }
            else if (ctrl is PowerLib.WinForms.Controls.XRadioButton xrbDark)
            {
                xrbDark.BackColor = xrbDark.Parent != null ? xrbDark.Parent.BackColor : PanelColor;
                xrbDark.ForeColor = ForeColor;
                xrbDark.OuterCircleColor = ForeColor;
            }
            else if (ctrl is CheckBox) { ctrl.BackColor = Color.Transparent; ctrl.ForeColor = ForeColor; }
            else if (ctrl is NumericUpDown nud) { nud.BackColor = Shade(25); nud.ForeColor = ForeColor; }
            else if (ctrl is UserControl ucDark) { ucDark.BackColor = ucDark.Parent is Panel ? PanelColor : BackColor; // the same surface as the panel it is on
                ucDark.ForeColor = ForeColor; }
            ApplyDarkNativeTheme(ctrl);
        }

        /// <summary>The theme for a part that was added after the window got its own.</summary>
        public static void ApplyTo(Control root)
        {
            ApplyThemeToControl(root);
            foreach (Control child in GetAllControls(root)) ApplyThemeToControl(child);
        }

        /// <summary>
        /// The colors of the tree are made for the dark themes. On a light background white becomes the normal text color and
        /// bright colors are darkened until they can be read; they keep their hue.
        /// </summary>
        public static Color Readable(Color text, Color back)
        {
            double behind = Luminance(back);
            if (behind < 0.5 || Contrast(text, behind) >= 4.5) return text;
            if (Math.Max(text.R, Math.Max(text.G, text.B)) - Math.Min(text.R, Math.Min(text.G, text.B)) < 12 && text.R > 200) return SystemColors.ControlText;
            for (int i = 0; i < 20 && Contrast(text, behind) < 4.5; i++)
                text = Color.FromArgb(text.R * 9 / 10, text.G * 9 / 10, text.B * 9 / 10);
            return text;
        }

        private static double Contrast(Color text, double behind) { return (behind + 0.05) / (Luminance(text) + 0.05); }

        private static double Luminance(Color c) { return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B); }

        private static double Linear(byte value)
        {
            double v = value / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        private static System.Collections.Generic.IEnumerable<Control> GetAllControls(Control parent)
        {
            foreach (Control ctrl in parent.Controls)
            {
                yield return ctrl;
                foreach (Control child in GetAllControls(ctrl))
                    yield return child;
            }
        }

        /// <summary>
        /// PropertyGrid creates its row editors (the small TextBox/ComboBox that
        /// appears when you click a property value) on demand, and resets their
        /// BackColor to the OS default (white) right after adding them - after this
        /// project's own theming pass already ran. Hooking ControlAdded/
        /// HandleCreated on the grid and every descendant lets a newly created
        /// editor be re-themed the moment it appears, on either a fresh selection or
        /// a live Dark/Light switch. Dark-vs-light is read from Globals.DarkMode at
        /// the time each event fires, so this stays correct across mode switches
        /// without needing to re-hook anything.
        /// </summary>
        private static void HookDarkModeDynamicChildren(PropertyGrid propertyGrid)
        {
            if (propertyGrid == null) return;

            propertyGrid.ControlAdded -= PropertyGrid_ControlAdded;
            propertyGrid.ControlAdded += PropertyGrid_ControlAdded;
            propertyGrid.HandleCreated -= PropertyGrid_HandleCreated;
            propertyGrid.HandleCreated += PropertyGrid_HandleCreated;

            foreach (Control child in propertyGrid.Controls)
                HookDarkModeDynamicChild(child);
        }

        private static void ApplyThemeToControl(Control ctrl)
        {
            if (Globals.DarkMode) ApplyToControl(ctrl);
            else ApplyLightToControl(ctrl);
        }

        private static void PropertyGrid_ControlAdded(object sender, ControlEventArgs e)
        {
            if (e == null || e.Control == null) return;
            HookDarkModeDynamicChild(e.Control);
            ApplyThemeToControl(e.Control);
        }

        private static void PropertyGrid_HandleCreated(object sender, EventArgs e)
        {
            if (sender is PropertyGrid propertyGrid)
            {
                RefreshNativeScrollbar(propertyGrid);
                ApplyThemeToControl(propertyGrid);
                foreach (Control child in propertyGrid.Controls)
                    ApplyThemeToControl(child);
            }
        }

        private static void HookDarkModeDynamicChild(Control control)
        {
            if (control == null) return;

            control.HandleCreated -= DarkDynamicControl_HandleCreated;
            control.HandleCreated += DarkDynamicControl_HandleCreated;
            control.ControlAdded -= DynamicControl_ControlAdded;
            control.ControlAdded += DynamicControl_ControlAdded;
            foreach (Control child in control.Controls)
                HookDarkModeDynamicChild(child);
        }

        private static void DynamicControl_ControlAdded(object sender, ControlEventArgs e)
        {
            if (e == null || e.Control == null) return;
            HookDarkModeDynamicChild(e.Control);
            ApplyThemeToControl(e.Control);
            if (e.Control is TextBoxBase || e.Control is ComboBox)
            {
                try { e.Control.BeginInvoke(new Action(() => ForcePropertyGridEditorTheme(e.Control))); } catch { }
                try { e.Control.BeginInvoke(new Action(() => ThemeActiveEditorsRecursive(e.Control))); } catch { }
            }
            else if (IsPropertyGridEditor(e.Control))
            {
                try { e.Control.BeginInvoke(new Action(() => ForcePropertyGridEditorTheme(e.Control))); } catch { }
            }
        }

        private static void ThemeActiveEditorsRecursive(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is TextBoxBase || c is ComboBox) ForcePropertyGridEditorTheme(c);
                if (c.Controls.Count > 0) ThemeActiveEditorsRecursive(c);
            }
        }

        private static bool IsPropertyGridEditor(Control c)
        {
            if (c is TextBoxBase || c is ComboBox)
            {
                Control p = c.Parent;
                while (p != null)
                {
                    if (p is PropertyGrid) return true;
                    p = p.Parent;
                }
            }
            return false;
        }

        /// <summary>
        /// Forces the theme-correct color onto a PropertyGrid row editor right
        /// after it is created, overriding the white BackColor PropertyGrid sets on
        /// it post-creation.
        /// </summary>
        private static void ForcePropertyGridEditorTheme(Control c)
        {
            if (c == null || c.IsDisposed) return;
            try
            {
                bool dark = Globals.DarkMode;
                Color darkBack = (c is ComboBox) ? Shade(20) : Shade(25);
                c.BackColor = dark ? darkBack : SystemColors.Window;
                c.ForeColor = dark ? ForeColor : SystemColors.ControlText;
                if (c is TextBoxBase tb) tb.BorderStyle = BorderStyle.FixedSingle;
                if (c.IsHandleCreated) RefreshNativeScrollbar(c);
                c.Invalidate(true);
            }
            catch { }
        }

        private static void DarkDynamicControl_HandleCreated(object sender, EventArgs e)
        {
            if (sender is Control control)
            {
                RefreshNativeScrollbar(control);
                ApplyThemeToControl(control);
                if (IsPropertyGridEditor(control))
                {
                    try { control.BeginInvoke(new Action(() => ForcePropertyGridEditorTheme(control))); } catch { }
                }
            }
        }

        private class DarkMenuRenderer : ToolStripProfessionalRenderer
        {
            public DarkMenuRenderer() : base(new DarkColorTable()) { }
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                var rect = new Rectangle(Point.Empty, e.Item.Size);
                using (var brush = new SolidBrush(e.Item.Selected ? Shade(70) : MenuItemColor))
                    e.Graphics.FillRectangle(brush, rect);
            }
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (var brush = new SolidBrush(Shade(20)))
                    e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                bool canSave = !(e.Item is Controls.SaveAllExcludeMenuItem saveItem) || saveItem.CanSave;
                e.TextColor = e.Item.Enabled && canSave ? ForeColor : Shade(120);
                base.OnRenderItemText(e);
            }
        }

        private class DarkColorTable : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin => MenuColor;
            public override Color MenuStripGradientEnd => MenuColor;
            public override Color MenuBorder => BorderColor;
            public override Color MenuItemBorder => BorderColor;
            public override Color MenuItemSelected => Shade(70);
            public override Color MenuItemSelectedGradientBegin => Shade(70);
            public override Color MenuItemSelectedGradientEnd => Shade(70);
            public override Color ToolStripDropDownBackground => MenuItemColor;
            public override Color ImageMarginGradientBegin => MenuItemColor;
            public override Color ImageMarginGradientMiddle => MenuItemColor;
            public override Color ImageMarginGradientEnd => MenuItemColor;
            public override Color SeparatorDark => BorderColor;
            public override Color SeparatorLight => BorderColor;
        }
    }
}
