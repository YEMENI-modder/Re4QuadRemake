using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Swaps controls' fonts to the embedded Arabic fonts (see AppFonts.cs for how they are
    /// loaded): IBM Plex Sans Arabic replaces Inter / any other font, KawkabMono replaces
    /// JetBrains Mono. Each control's size/unit is kept. The style is kept when the family
    /// has it; the embedded file is Bold only, so any other style becomes Bold.
    ///
    /// Active ONLY while Globals.BackupConfigs.LangID == "Arabic" (checked inside
    /// ApplyToControl itself, so every caller - DarkMode.Apply/ApplyLight, StartLoadLangFile -
    /// is gated the same way).
    ///
    /// Never touched: SplashScreenForm (whole subtree).
    /// </summary>
    public static class ArabicFont
    {
        public static bool ShouldApply()
        {
            return Globals.BackupConfigs != null
                && string.Equals(Globals.BackupConfigs.LangID, "Arabic", StringComparison.OrdinalIgnoreCase);
        }

        public static void ApplyToControl(Control root)
        {
            if (root == null || !ShouldApply())
            {
                return;
            }

            if (root is Re4QuadExtremeEditor.src.Forms.SplashScreenForm)
            {
                return;
            }

            FontFamily family = AppFonts.ArabicFamily;
            if (family == null)
            {
                return;
            }

            ApplyRecursive(root, family);
        }

        /// <summary>
        /// True if the string contains at least one Arabic-script character (main Arabic
        /// block plus Arabic Supplement/Extended-A/Presentation Forms, which cover the
        /// combining/variant letters some translated strings use). A string with no Arabic
        /// letters at all - e.g. pure English - returns false and keeps its original font.
        /// </summary>
        private static bool ContainsArabic(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            foreach (char c in text)
            {
                if ((c >= '\u0600' && c <= '\u06FF')   // Arabic
                    || (c >= '\u0750' && c <= '\u077F') // Arabic Supplement
                    || (c >= '\u08A0' && c <= '\u08FF') // Arabic Extended-A
                    || (c >= '\uFB50' && c <= '\uFDFF') // Arabic Presentation Forms-A
                    || (c >= '\uFE70' && c <= '\uFEFF') // Arabic Presentation Forms-B
                    )
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True if the font already is one of the two Arabic fonts (Plex or KawkabMono).</summary>
        private static bool IsArabicFont(Font f)
        {
            if (f == null) return false;
            FontFamily p = AppFonts.ArabicFamily;
            FontFamily k = AppFonts.KawkabMonoFamily;
            string n = f.FontFamily.Name;
            return (p != null && string.Equals(n, p.Name, StringComparison.OrdinalIgnoreCase))
                || (k != null && string.Equals(n, k.Name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>JetBrains Mono -> KawkabMono, everything else (Inter, system fonts...) -> IBM Plex Sans Arabic.</summary>
        private static FontFamily TargetFamilyFor(Font f)
        {
            FontFamily mono = AppFonts.MonoFamily;
            FontFamily kawkab = AppFonts.KawkabMonoFamily;
            if (kawkab != null && f != null && mono != null
                && string.Equals(f.FontFamily.Name, mono.Name, StringComparison.OrdinalIgnoreCase))
            {
                return kawkab;
            }
            return AppFonts.ArabicFamily;
        }

        // The font a control / item had before it was changed here, for the way back to another language.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, Font> before
            = new System.Runtime.CompilerServices.ConditionalWeakTable<object, Font>();

        private static Font ToArabicFont(object owner, Font cur)
        {
            before.Remove(owner);
            before.Add(owner, cur);
            return ToArabicFont(cur);
        }

        private static Font ToArabicFont(Font cur)
        {
            FontFamily fam = TargetFamilyFor(cur);
            return fam == null ? cur : AppFonts.FromFamily(fam, cur.Size, cur.Style, cur.Unit, cur.GdiCharSet);
        }

        // Controls / items already hooked to TextChanged (weak, so closed forms can be collected).
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> hooked
            = new System.Runtime.CompilerServices.ConditionalWeakTable<object, object>();

        /// <summary>
        /// Swaps the font of ONE control the moment its text becomes Arabic. Needed because the
        /// translation texts are often assigned AFTER ArabicFont.ApplyToControl already ran
        /// (e.g. MainForm: DarkMode.Apply first, StartUpdateTranslation later), so at apply time
        /// the text was still English, ContainsArabic returned false and the control kept
        /// Inter/JetBrains Mono, which have no Arabic glyphs (shown as empty rectangles).
        /// </summary>
        private static void HookControl(Control ctrl)
        {
            object dummy;
            if (hooked.TryGetValue(ctrl, out dummy))
            {
                return;
            }
            hooked.Add(ctrl, ctrl);
            ctrl.TextChanged += (sender, e) =>
            {
                try
                {
                    Control c = (Control)sender;
                    if (!ShouldApply() || !ContainsArabic(c.Text)) return;
                    Font cur = c.Font;
                    if (cur != null && !IsArabicFont(cur))
                    {
                        c.Font = ToArabicFont(c, cur);
                    }
                }
                catch (Exception) { }
            };
        }

        private static void HookToolStripItem(ToolStripItem item)
        {
            object dummy;
            if (hooked.TryGetValue(item, out dummy))
            {
                return;
            }
            hooked.Add(item, item);
            item.TextChanged += (sender, e) =>
            {
                try
                {
                    ToolStripItem it = (ToolStripItem)sender;
                    if (!ShouldApply() || !ContainsArabic(it.Text)) return;
                    Font cur = it.Font;
                    if (cur != null && !IsArabicFont(cur))
                    {
                        it.Font = ToArabicFont(it, cur);
                    }
                }
                catch (Exception) { }
            };
        }

        private static void ApplyRecursive(Control ctrl, FontFamily family)
        {
            HookControl(ctrl);

            try
            {
                Font current = ctrl.Font;
                if (current != null && (ContainsArabic(ctrl.Text) || ctrl is TreeView || ctrl is ListBox || ctrl is ListView) && !IsArabicFont(current))
                {
                    ctrl.Font = ToArabicFont(ctrl, current);
                }
            }
            catch (Exception)
            {
            }

            foreach (Control child in ctrl.Controls)
            {
                ApplyRecursive(child, family);
            }

            // Menu/tool strip items are not child Controls, so they need their own walk
            // (including drop-down sub-menus).
            ToolStrip toolStrip = ctrl as ToolStrip;
            if (toolStrip != null)
            {
                ApplyToolStripItems(toolStrip.Items, family);
            }
        }

        private static void ApplyToolStripItems(ToolStripItemCollection items, FontFamily family)
        {
            foreach (ToolStripItem item in items)
            {
                HookToolStripItem(item);

                try
                {
                    Font current = item.Font;
                    if (current != null && ContainsArabic(item.Text) && !IsArabicFont(current))
                    {
                        item.Font = ToArabicFont(item, current);
                    }
                }
                catch (Exception)
                {
                }

                ToolStripDropDownItem dropDownItem = item as ToolStripDropDownItem;
                if (dropDownItem != null && dropDownItem.HasDropDownItems)
                {
                    ApplyToolStripItems(dropDownItem.DropDownItems, family);
                }
            }
        }

        /// <summary>
        /// After the language changed while the program runs: the fonts of a form go from Inter / JetBrains Mono to the
        /// Arabic ones, or back.
        /// </summary>
        public static void SwitchFonts(Control root)
        {
            if (root == null || root is Re4QuadExtremeEditor.src.Forms.SplashScreenForm) return;
            var fonts = new List<KeyValuePair<Control, Font>>();
            Collect(root, fonts); // first all of them: a control takes the font of its parent
            foreach (var pair in fonts)
            {
                Font now = SwitchedFont(pair.Key, pair.Value);
                if (now != null) pair.Key.Font = now;
            }
            ApplyToControl(root);
        }

        private static void Collect(Control control, List<KeyValuePair<Control, Font>> fonts)
        {
            if (control.Font != null) fonts.Add(new KeyValuePair<Control, Font>(control, control.Font));
            ToolStrip strip = control as ToolStrip;
            if (strip != null) SwitchItems(strip.Items);
            foreach (Control child in control.Controls) Collect(child, fonts);
        }

        private static void SwitchItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                ToolStripDropDownItem menu = item as ToolStripDropDownItem;
                if (menu != null && menu.HasDropDownItems) SwitchItems(menu.DropDownItems);
                Font now = SwitchedFont(item, item.Font);
                if (now != null) item.Font = now;
            }
        }

        /// <summary>Null = this font stays.</summary>
        private static Font SwitchedFont(object owner, Font font)
        {
            if (font == null) return null;
            Font old;
            if (!ShouldApply() && IsArabicFont(font) && before.TryGetValue(owner, out old)) return old;
            Func<FontFamily, string, bool> isFamily = (f, name) => string.Equals((f == null ? name : f.Name).Replace(" ", ""), font.FontFamily.Name.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
            if (ShouldApply() ? isFamily(AppFonts.InterFamily, "Inter") : isFamily(AppFonts.ArabicFamily, "IBM Plex Sans Arabic")) return AppFonts.Inter(font.Size, font.Style, font.Unit, font.GdiCharSet);
            if (ShouldApply() ? isFamily(AppFonts.MonoFamily, "JetBrains Mono") : isFamily(AppFonts.KawkabMonoFamily, "KawkabMono")) return AppFonts.JetBrainsMono(font.Size, font.Style, font.Unit, font.GdiCharSet);
            return null;
        }

        /// <summary>
        /// Applies the font to every currently-open Form. Called once from
        /// Utils.StartLoadLangFile right after the language file loads.
        /// </summary>
        public static void ApplyToAllOpenForms()
        {
            if (!ShouldApply())
            {
                return;
            }

            // FormCollection has no public CopyTo, so snapshot it by hand (applying a font can
            // trigger layout, and the snapshot keeps the enumeration safe from list changes).
            List<Form> forms = new List<Form>();
            foreach (Form form in Application.OpenForms)
            {
                forms.Add(form);
            }

            foreach (Form form in forms)
            {
                ApplyToControl(form);
            }
        }
    }
}
