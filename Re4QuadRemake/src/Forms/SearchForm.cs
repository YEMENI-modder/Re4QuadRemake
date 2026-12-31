using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    public partial class SearchForm : Form
    {
        public event Re4QuadExtremeEditor.src.Class.CustomDelegates.ReturnSearch Search;

        object[] List = new object[0];
        object selected = null;

        public SearchForm(object[] List, object SelectedObj = null)
        {
            InitializeComponent();

            MouseWheel += SearchForm_MouseWheel;
            textBoxSearch.MouseWheel += SearchForm_MouseWheel;

            KeyPreview = true;

            textBoxSearch.KeyDown += TextBoxSearch_KeyDown;

            listBoxCont.Items.AddRange(List);
            this.List = List;

            // Mono/Wine's ObjectCollection.Contains/IndexOf (unlike .NET's) throws instead of
            // safely returning false/-1 when passed a null value - guard it explicitly here
            // rather than relying on Contains' own null-handling.
            if (SelectedObj != null && listBoxCont.Items.Contains(SelectedObj))
            {
                listBoxCont.SelectedIndex = listBoxCont.Items.IndexOf(SelectedObj);
                selected = SelectedObj;
            }
            else
            {
                if (listBoxCont.Items.Count != 0)
                {
                    listBoxCont.SelectedIndex = 0;
                }
            }

            checkBoxFilterMode.SuspendLayout();
            checkBoxFilterMode.Checked = Globals.SearchFilterMode;
            checkBoxFilterMode.ResumeLayout();

            if (Lang.LoadedTranslation)
            {
                StartUpdateTranslation();
            }

            if (Globals.DarkMode)
            {
                DarkMode.Apply(this);
            }
            else
            {
                DarkMode.ApplyLight(this);
            }
        }

        private void TextBoxSearch_KeyDown(object sender, KeyEventArgs e)
        {
            int page = Math.Max(1, listBoxCont.ClientSize.Height / listBoxCont.ItemHeight - 1);
            int step;
            switch (e.KeyCode)
            {
                case Keys.Up: step = -1; break;
                case Keys.Down: step = 1; break;
                case Keys.PageUp: step = -page; break;
                case Keys.PageDown: step = page; break;
                default: return;
            }
            if (listBoxCont.Items.Count > 0)
                listBoxCont.SelectedIndex = Math.Max(0, Math.Min(listBoxCont.Items.Count - 1, listBoxCont.SelectedIndex + step));
            e.Handled = e.SuppressKeyPress = true;
        }

        private void SearchForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        }

        private void Control_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && listBoxCont.SelectedIndex > -1)
            {
                Search?.Invoke(listBoxCont.SelectedItem);
                Close();
            }
        }
        private void listBoxCont_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (listBoxCont.SelectedIndex > -1)
            {
                Search?.Invoke(listBoxCont.SelectedItem);
                Close();
            }
         
        }

        private void textBoxSearch_TextChanged(object sender, EventArgs e)
        {
            if (textBoxSearch.Text != "")
            {
                if (Globals.SearchFilterMode)
                {
                    string ToSearch = textBoxSearch.Text.ToUpper();

                    var res = (from obj in List
                               where obj.ToString().ToUpper().Contains(ToSearch)
                               select obj).ToArray();

                    listBoxCont.SuspendLayout();
                    listBoxCont.Items.Clear();
                    listBoxCont.Items.AddRange(res);
                    listBoxCont.ResumeLayout();
                }

                for (int i = 0; i < listBoxCont.Items.Count; i++)
                {
                    string cont = listBoxCont.Items[i].ToString().ToUpper();
                    if (cont.Contains(textBoxSearch.Text.ToUpper()))
                    {
                        listBoxCont.SelectedIndex = i;
                        break;
                    }
                }
            }
            else
            {
                if (Globals.SearchFilterMode)
                {
                    listBoxCont.SuspendLayout();
                    listBoxCont.Items.Clear();
                    listBoxCont.Items.AddRange(List);

                    if (selected != null && listBoxCont.Items.Contains(selected))
                    {
                        listBoxCont.SelectedIndex = listBoxCont.Items.IndexOf(selected);
                    }
                    else
                    {
                        if (listBoxCont.Items.Count != 0)
                        {
                            listBoxCont.SelectedIndex = 0;
                        }
                    }

                    listBoxCont.ResumeLayout();
                }
             
            }

        }

        private void listBoxCont_MouseUp(object sender, MouseEventArgs e)
        {
            listBoxCont.Focus();
        }

        private void SearchForm_MouseWheel(object sender, MouseEventArgs e)
        {
            if (listBoxCont.Items.Count == 0) return;
            if (sender == this && listBoxCont.ContainsFocus) return;
            if (e is HandledMouseEventArgs handled) handled.Handled = true;
            int scroll = e.Delta / 40;
            listBoxCont.TopIndex = Math.Max(0, Math.Min(listBoxCont.Items.Count - 1, listBoxCont.TopIndex - scroll));
        }

        private void checkBoxFilterMode_CheckedChanged(object sender, EventArgs e)
        {
            // HopeTextBox.Focus() internally calls BeginInvoke on its base textbox, which
            // throws if the control's window handle hasn't been created yet - unlike the
            // plain TextBox this replaced, which silently no-ops in that case. This handler
            // fires as a side effect of "checkBoxFilterMode.Checked = ..." being set from
            // the constructor (before the form/its handle exists), so guard with
            // IsHandleCreated instead of relying on the constructor's timing.
            if (textBoxSearch.IsHandleCreated)
                textBoxSearch.Focus();
            Globals.SearchFilterMode = checkBoxFilterMode.Checked;
            if (Globals.SearchFilterMode)
            {
                if (textBoxSearch.Text != "")
                {

                    string ToSearch = textBoxSearch.Text.ToUpper();

                    var res = (from obj in List
                               where obj.ToString().ToUpper().Contains(ToSearch)
                               select obj).ToArray();

                    listBoxCont.SuspendLayout();
                    listBoxCont.Items.Clear();
                    listBoxCont.Items.AddRange(res);
                    listBoxCont.ResumeLayout();

                    for (int i = 0; i < listBoxCont.Items.Count; i++)
                    {
                        string cont = listBoxCont.Items[i].ToString().ToUpper();
                        if (cont.Contains(textBoxSearch.Text.ToUpper()))
                        {
                            listBoxCont.SelectedIndex = i;
                            break;
                        }
                    }
                }

            }
            else
            {
                listBoxCont.SuspendLayout();
                listBoxCont.Items.Clear();
                listBoxCont.Items.AddRange(List);

                if (selected != null && listBoxCont.Items.Contains(selected))
                {
                    listBoxCont.SelectedIndex = listBoxCont.Items.IndexOf(selected);
                }
                else
                {
                    if (listBoxCont.Items.Count != 0)
                    {
                        listBoxCont.SelectedIndex = 0;
                    }
                }
                listBoxCont.ResumeLayout();
            }
        }

        private void listBoxCont_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBoxCont.SelectedIndex > -1)
            {
                selected = listBoxCont.SelectedItem;
            }
            else 
            {
                selected = null;
            }
        }

        void StartUpdateTranslation() 
        {
            this.Text = Lang.GetText(eLang.SearchForm);
            checkBoxFilterMode.Text = Lang.GetText(eLang.checkBoxFilterMode);
        }
    }
}
