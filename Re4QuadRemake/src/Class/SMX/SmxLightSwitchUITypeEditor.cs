using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Re4Lit;

namespace Re4QuadExtremeEditor.src.Class.SMX
{
    /// <summary>
    /// Modal editor for SMX LightSwitch (LitSelectMask): a checkbox per LIT light (bit n = light n of the active LIT group).
    /// </summary>
    public class SmxLightSwitchUITypeEditor : UITypeEditor
    {
        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) { return UITypeEditorEditStyle.Modal; }

        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            uint mask = value is uint u ? u : 0xFFFFFFFFu;

            LitCut cut = null;
            try { ulong sig; int g; cut = LitSceneBuilder.BuildCurrentCut(out sig, out g); } catch { cut = null; }

            using (Form form = new Form())
            using (CheckedListBox list = new CheckedListBox())
            using (Label info = new Label())
            {
                form.Text = Lang.GetText(eLang.SmxLightSwitchTitle);
                form.StartPosition = FormStartPosition.CenterParent;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MinimizeBox = false;
                form.MaximizeBox = false;
                form.ShowInTaskbar = false;
                form.ClientSize = new Size(420, 520);

                info.Dock = DockStyle.Top;
                info.Height = 36;
                info.Padding = new Padding(6, 6, 6, 0);
                info.Text = cut == null ? Lang.GetText(eLang.SmxLightSwitchInfoNoLit)
                                        : string.Format(Lang.GetText(eLang.SmxLightSwitchInfoLit), LitSceneBuilder.ActiveGroup);

                list.Dock = DockStyle.Fill;
                list.CheckOnClick = true;
                list.IntegralHeight = false;
                for (int i = 0; i < 32; i++)
                {
                    string text = i.ToString("00") + "  ";
                    if (cut != null && i < cut.Lights.Count)
                    {
                        LitLight l = cut.Lights[i];
                        text += string.Format(Lang.GetText(eLang.SmxLightSwitchLight), l.Type, l.EnableMask.ToString("X2"), l.R, l.G, l.B);
                        if (!l.IsActive) text += "  " + Lang.GetText(eLang.SmxLightSwitchLightOff);
                    }
                    else text += cut == null ? Lang.GetText(eLang.SmxLightSwitchNoLitLoaded) : Lang.GetText(eLang.SmxLightSwitchNoLight);
                    list.Items.Add(text, ((mask >> i) & 1u) != 0);
                }

                FlowLayoutPanel bottom = new FlowLayoutPanel();
                bottom.Dock = DockStyle.Bottom;
                bottom.Height = 40;
                bottom.FlowDirection = FlowDirection.RightToLeft;
                var ok = Forms.PresetUi.NewButton(Lang.GetText(eLang.buttonOK), 90, (s, e) => form.DialogResult = DialogResult.OK);
                var cancel = Forms.PresetUi.NewButton(Lang.GetText(eLang.buttonCancel), 90, (s, e) => form.DialogResult = DialogResult.Cancel);
                var allOn = Forms.PresetUi.NewButton(Lang.GetText(eLang.SmxLightSwitchAllOn), 90, (s, e) => { for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, true); });
                var allOff = Forms.PresetUi.NewButton(Lang.GetText(eLang.SmxLightSwitchAllOff), 90, (s, e) => { for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, false); });
                bottom.Controls.Add(cancel);
                bottom.Controls.Add(ok);
                bottom.Controls.Add(allOff);
                bottom.Controls.Add(allOn);

                form.Controls.Add(list);
                form.Controls.Add(bottom);
                form.Controls.Add(info);
                form.KeyPreview = true; // an XButton cannot be the AcceptButton / CancelButton
                form.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter) form.DialogResult = DialogResult.OK;
                    else if (e.KeyCode == Keys.Escape) form.DialogResult = DialogResult.Cancel;
                };
                if (Globals.DarkMode) DarkMode.Apply(form);

                if (form.ShowDialog() != DialogResult.OK) return value;
                uint result = 0;
                for (int i = 0; i < 32; i++) if (list.GetItemChecked(i)) result |= (1u << i);
                return result;
            }
        }
    }
}
