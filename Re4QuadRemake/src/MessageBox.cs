using System;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Every message box of the editor goes through here: code inside the Re4QuadExtremeEditor.src namespace that writes
    /// "MessageBox.Show" gets this class instead of the WinForms one.
    /// A message box without an owner belongs to no window of the editor, so when it closes Windows can activate
    /// another program. This one always has the front window of the editor as owner, and it hides the
    /// loading window (always on top) while it is open.
    /// </summary>
    public static class MessageBox
    {
        /// <summary>Before any message is shown (open menus must close).</summary>
        public static Action Opening;

        public static DialogResult Show(string text) { return Show(null, text, "", MessageBoxButtons.OK, MessageBoxIcon.None); }

        public static DialogResult Show(string text, string caption) { return Show(null, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None); }

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons) { return Show(null, text, caption, buttons, MessageBoxIcon.None); }

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon) { return Show(null, text, caption, buttons, icon); }

        public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            Opening?.Invoke();
            using (LoadingForm.HideTemporarily())
            {
                return System.Windows.Forms.MessageBox.Show(owner ?? FindOwner(), text, caption, buttons, icon);
            }
        }

        /// <summary>The dialog on top, else the main form. Null while nothing is visible or from another thread.</summary>
        private static IWin32Window FindOwner()
        {
            try
            {
                Form main = null;
                FormCollection forms = Application.OpenForms;
                for (int i = forms.Count - 1; i >= 0; i--)
                {
                    Form form = forms[i];
                    if (form == null || form.IsDisposed || !form.IsHandleCreated || form.InvokeRequired || !form.Visible) continue;
                    if (form.Modal) return form;
                    if (form is MainForm) main = form;
                }
                return main;
            }
            catch (Exception)
            {
                // OpenForms can change while the loading window (another thread) opens or closes
                return null;
            }
        }
    }
}
