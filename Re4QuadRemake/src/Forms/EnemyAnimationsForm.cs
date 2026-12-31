using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>Every animation of the selected enemy. Choosing one plays it; the window stays open and follows the selection.</summary>
    public class EnemyAnimationsForm : Form
    {
        private sealed class Row
        {
            public int Number;      // counted from the standing animation, like Next / Previous Animation
            public string File;
            public int Frames;
            public Em34Motions.Info Info;
        }

        private readonly Func<EmModels.Enemy> selectedEnemy;
        private readonly Action<int> play;
        private readonly Label title = new Label();
        private readonly PresetListBox list;
        private readonly Timer timer = new Timer { Interval = 300 };
        private EmModels.Enemy shown;
        private int shownNumber;
        private bool filling;

        /// <param name="selectedEnemy">Null when no enemy with animations is selected.</param>
        public EnemyAnimationsForm(Func<EmModels.Enemy> selectedEnemy, Action<int> play)
        {
            this.selectedEnemy = selectedEnemy;
            this.play = play;
            Text = Lang.GetText(eLang.EnemyAnimationsTitle);
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = new Size(340, 440);
            MinimumSize = new Size(280, 260);
            Font = AppFonts.Inter(9F, FontStyle.Regular);

            title.SetBounds(12, 10, 316, 36);
            title.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            list = new PresetListBox(24, true, PaintRow);
            list.SetBounds(12, 50, 316, 336);
            list.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
            list.SelectedIndexChanged += (s, e) =>
            {
                Row row = list.SelectedItem as Row;
                if (row == null || filling) return;
                shownNumber = row.Number;
                this.play(row.Number);
                ShowWhen();
            };
            var first = PresetUi.NewButton(Lang.GetText(eLang.toolStripMenuItemFirstEnemyAnimation), 210, (s, e) => this.play(0));
            var close = PresetUi.NewButton(Lang.GetText(eLang.Credits_buttonCLOSE), 90, (s, e) => Close());
            first.Location = new Point(12, 398);
            close.Location = new Point(238, 398);
            first.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            close.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            Controls.AddRange(new Control[] { title, list, first, close });

            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            PresetUi.ApplyTheme(this);
            BackColor = PresetUi.Back;
            list.BackColor = PresetUi.ListBack;
            title.ForeColor = PresetUi.Text;
            PresetUi.StyleButton(first, false);
            PresetUi.StyleButton(close, false);

            timer.Tick += (s, e) => Follow();
            timer.Start();
            Fill();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }

        /// <summary>Another enemy was selected, or the animation was changed from the menu.</summary>
        private void Follow()
        {
            if (selectedEnemy() != shown) Fill();
            else if (shownNumber != Globals.EnemyAnimationNumber) SelectCurrent();
        }

        private void Fill()
        {
            shown = selectedEnemy();
            filling = true;
            list.BeginUpdate();
            list.Items.Clear();
            if (shown != null)
            {
                for (int i = 0; i < shown.Animator.MotionCount; i++)
                {
                    int entry, frames;
                    shown.Animator.GetMotionInfo(i, out entry, out frames);
                    list.Items.Add(new Row { Number = i - shown.Animator.StandingMotion, Info = shown.Animator.MotionName(i), File = shown.Animator.ArchiveName + "_" + entry.ToString("D3") + ".FCV", Frames = frames });
                }
            }
            list.EndUpdate();
            filling = false;
            SelectCurrent();
        }

        /// <summary>em34: when the enemy uses this motion.</summary>
        private void ShowWhen()
        {
            string head = shown == null ? Lang.GetText(eLang.EnemyAnimationsSelect) : string.Format(Lang.GetText(eLang.EnemyAnimationsOf), shown.Animator.ArchiveName, shown.Animator.MotionCount);
            Em34Motions.Info info = shown == null || shown.Animator.MotionCount == 0 ? null : shown.Animator.MotionName(shown.Animator.MotionOf(shownNumber));
            title.Text = info == null ? head : head + Environment.NewLine + Lang.T(info.When);
            title.Height = info == null ? 36 : 62;
            int top = title.Bottom + 4;
            if (list.Top != top) list.SetBounds(list.Left, top, list.Width, list.Bottom - top);
        }

        private void SelectCurrent()
        {
            shownNumber = Globals.EnemyAnimationNumber;
            ShowWhen();
            if (shown == null || list.Items.Count == 0) return;
            filling = true;
            list.SelectedIndex = shown.Animator.MotionOf(shownNumber);
            filling = false;
        }

        private void PaintRow(Graphics g, Rectangle bounds, object item, bool selected)
        {
            Row row = (Row)item;
            Color back = row.Number == 0 ? PresetUi.Text : PresetUi.Muted;
            PresetUi.DrawLine(g, "#" + row.Number, Font, new Rectangle(8, 0, 48, bounds.Height), PresetUi.Text);
            string text = row.File + (row.Info != null ? "  " + Lang.T(row.Info.Name) : row.Number == 0 ? "  " + Lang.GetText(eLang.EnemyAnimationsStanding) : "");
            PresetUi.DrawLine(g, text, Font, new Rectangle(58, 0, bounds.Width - 58 - 70, bounds.Height), back);
            string length = row.Frames == 0 ? "-" : (row.Frames / 30.0).ToString("0.0") + " s";
            PresetUi.DrawLine(g, length, Font, new Rectangle(bounds.Width - 64, 0, 60, bounds.Height), PresetUi.Muted);
        }
    }
}
