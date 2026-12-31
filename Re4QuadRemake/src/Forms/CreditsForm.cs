using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>
    /// Credits: who made the program, what it is built on, the thanks, the libraries, and the text of every license
    /// (the files of the "Licenses" folder next to the program). To add an entry, add an Entry(...) line to its page.
    /// </summary>
    public sealed class CreditsForm : Form
    {
        private const int Side = 20, NavWidth = 190, HeaderHeight = 84, FooterHeight = 52, CardPad = 14, Gap = 12;

        private readonly bool rtl = Lang.LoadedTranslation && string.Equals(Globals.BackupConfigs.LangID, "Arabic", StringComparison.OrdinalIgnoreCase);
        private readonly PresetListBox pages;
        private readonly Panel content;
        private readonly List<Panel> built = new List<Panel>();
        private readonly List<KeyValuePair<Control, Color>> colors = new List<KeyValuePair<Control, Color>>();

        private Panel page, card;
        private int pageY, cardY;

        private static Color Accent { get { return Globals.DarkMode ? (Globals.PinkTheme ? DarkMode.AccentText : Color.FromArgb(96, 165, 250)) : Color.FromArgb(20, 88, 180); } }
        private static Color Gold { get { return Globals.DarkMode ? Color.FromArgb(240, 190, 90) : Color.FromArgb(150, 95, 0); } }

        public CreditsForm()
        {
            Text = Lang.GetText(eLang.CreditsForm);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(860, 600);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

            BuildHeader();

            pages = new PresetListBox(38, true, PaintPage) { Bounds = new Rectangle(rtl ? ClientSize.Width - Side - NavWidth : Side, HeaderHeight, NavWidth, ClientSize.Height - HeaderHeight - FooterHeight), Font = AppFonts.Inter(9F, FontStyle.Bold), Cursor = Cursors.Hand };
            foreach (eLang name in new[] { eLang.Credits_PageAbout, eLang.Credits_PageProjects, eLang.Credits_PageThanks, eLang.Credits_PageLibraries, eLang.Credits_PageLicenses }) pages.Items.Add(Lang.GetText(name));
            pages.SelectedIndexChanged += (s, e) => ShowPage(pages.SelectedIndex);
            Controls.Add(pages);

            content = new Panel { Bounds = new Rectangle(rtl ? Side : Side + NavWidth + Gap, HeaderHeight, ClientSize.Width - 2 * Side - NavWidth - Gap, pages.Height), BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(content);

            var close = PresetUi.NewButton(Lang.GetText(eLang.Credits_buttonCLOSE), 110, (s, e) => Close());
            close.Location = new Point(rtl ? Side : ClientSize.Width - Side - close.Width, ClientSize.Height - 41);
            Controls.Add(close);

            BuildAbout();
            BuildProjects();
            BuildThanks();
            BuildLibraries();
            BuildLicenses();

            PresetUi.ApplyTheme(this);
            foreach (var color in colors) color.Key.ForeColor = color.Value;
            foreach (Panel p in built) p.BackColor = PresetUi.Back;
            foreach (Control c in built.SelectMany(p => p.Controls.Cast<Control>()).Where(c => c is Panel)) c.BackColor = PresetUi.ListBack;
            foreach (Label label in colors.Select(color => color.Key).OfType<Label>()) label.BackColor = label.Parent.BackColor;
            pages.SelectedIndex = 0;
        }

        // ---------------------------------------------------------------- pages

        private void BuildAbout()
        {
            NewPage();
            NewCard("Re4QuadRemake", Accent, Lang.GetText(eLang.Credits_By));
            Body(eLang.Credits_About);
            Links(Link(eLang.Credits_ThisProject, "https://github.com/YEMENI-modder/RE4-Quad-Remake"));
            EndCard();

            // said on the first page, on purpose
            NewCard(Lang.GetText(eLang.Credits_AiTitle), Gold, "Claude (Anthropic), Codex (OpenAI)");
            Body(eLang.Credits_Ai);
            Line(Lang.GetText(eLang.Credits_AiModels), 8.5F, FontStyle.Bold, PresetUi.Text);
            EndCard();

            NewCard(Lang.GetText(eLang.Credits_Accounts), Accent, null);
            Body(eLang.Credits_AccountsText);
            Links(Link("GitHub", "https://github.com/YEMENI-modder"), Link("Discord", "https://discord.com/users/877275851136319499"));
            EndCard();
        }

        private void BuildProjects()
        {
            NewPage(eLang.Credits_ProjectsIntro);
            Entry("Re4QuadExtremeEditor", "JADERLINK", eLang.Credits_Extreme, Link("GitHub", "https://github.com/JADERLINK/Re4QuadExtremeEditor"), Link(eLang.Credits_Blog, "https://jaderlink.blogspot.com/"),
                Link("YouTube", "https://www.youtube.com/@JADERLINK"), Link(eLang.Credits_Donate, "https://jaderlink.github.io/Donate/"));
            Entry("Re4QuadNewAge", "JADERLINK", eLang.Credits_NewAge, Link("GitHub", "https://github.com/JADERLINK/Re4QuadNewAge"));
            Entry("Re4QuadNewAge-Modded", "Rxuf", eLang.Credits_NewAgeModded, Link("GitHub", "https://github.com/Nawafxxxr/Re4QuadNewAge-Modded"));
            Entry("RE4QuadUltimateEditor", "JADERLINK feat. Renzk", eLang.Credits_Ultimate, Link("GitHub", "https://github.com/JADERLINK/RE4QuadUltimateEditor"));
            Entry("Re4QuadX", "r3nzk", eLang.Credits_X, Link("GitHub", "https://github.com/r3nzk/Re4QuadX"));
            Entry("Re4Quad Sqze", null, eLang.Credits_Sqze);
            Entry("Dark Mode", "mualzahrani-wq", eLang.Credits_Dark, Link("GitHub", "https://github.com/mualzahrani-wq/Re4QuadExtremeEditor"));
            Entry("Quad64", "David Benepe (DavidSM64)", eLang.Credits_Quad64, Link("GitHub", "https://github.com/DavidSM64/Quad64"));
            Entry("ImGuizmo", "Cedric Guillemet", eLang.Credits_Imguizmo, Link("GitHub", "https://github.com/CedricGuillemet/ImGuizmo"));
            Entry("Lordvinc", null, eLang.Credits_Lordvinc, Link("GitHub", "https://github.com/Lordvinc"), Link(eLang.Credits_Blog, "https://lordvinc.blogspot.com/"), Link("YouTube", "https://www.youtube.com/@Lordvinc"));
        }

        private void BuildThanks()
        {
            NewPage();
            NewCard("Player7z", Gold, null);
            Body(eLang.Credits_Player7z);
            EndCard();
            Entry("Mr.Curious", null, eLang.Credits_Curious, Link(eLang.Credits_Link, "https://docs.google.com/document/d/1XWXl8naf8NZhV0k56cdAPYTOobgOcmVtHN1QYQnC7mA"));

            NewCard(Lang.GetText(eLang.Credits_Testers), Accent, null);
            Body(eLang.Credits_TestersText);
            Names("Player7z", "rekoodai", "Wizx", Lang.GetText(eLang.Credits_Ayman), "L7N", "Botato", "Kaiyo", "Omar", "Willow", "Samer");
            Line(Lang.GetText(eLang.Credits_Many), 8.25F, FontStyle.Regular, PresetUi.Muted);
            EndCard();

            Entry("Son of Persia", "RE4UHD Toolset", eLang.Credits_Persia, Link(eLang.Credits_Link, "https://residentevilmodding.boards.net/thread/9780/2018-re4uhd-toolset-persia-released"));
            Entry("emoose", "re4-research", eLang.Credits_Emoose, Link("GitHub", "https://github.com/emoose/re4-research"));
        }

        private void BuildLibraries()
        {
            NewPage(eLang.Credits_LibrariesIntro);
            NewCard(Lang.GetText(eLang.Credits_GroupLibraries), Accent, null);
            Row("OpenTK, OpenTK.GLControl", "Stefanos Apostolopoulos", eLang.Credits_LibOpenTK, "MIT", "https://opentk.net/");
            Row("Newtonsoft.Json", "James Newton-King", eLang.Credits_LibJson, "MIT", "https://www.newtonsoft.com/json");
            Row("ReaLTaiizor", "Taiizor", eLang.Credits_LibControls, "MIT", "https://github.com/Taiizor/ReaLTaiizor");
            Row("PowerLib.WinForms", "muxiang", eLang.Credits_LibControls, "MIT", "https://github.com/muxiang/PowerLib");
            Row("TGASharpLib", "Zelenskyi Alexandr", eLang.Credits_LibTga, "MIT", "https://github.com/ALEXGREENALEX/TGASharpLib");
            Row("DDSReaderSharp", "Zelenskyi Alexandr", eLang.Credits_LibDds, "MIT", "https://github.com/ALEXGREENALEX/DDSReaderSharp");
            Row("SimpleEndianBinaryIO", "JADERLINK", eLang.Credits_LibEndian, "MIT", "https://github.com/JADERLINK/SimpleEndianBinaryIO");
            EndCard();

            NewCard(Lang.GetText(eLang.Credits_GroupTools), Accent, null);
            Row("RE4 BIN & TPL Tool", "JADERLINK", eLang.Credits_ToolBin, "MIT", "https://github.com/JADERLINK/RE4-UHD-BIN-TOOL");
            Row("RE4 SMD Tool", "JADERLINK", eLang.Credits_ToolSmd, "MIT", "https://github.com/JADERLINK/RE4-UHD-SCENARIO-SMD-TOOL");
            Row("DATUDAS Tool", "JADERLINK", eLang.Credits_ToolUdas, "MIT", "https://github.com/JADERLINK/JADERLINK_DATUDAS_TOOL");
            Row("RE4 EFF Split Tool", "JADERLINK", eLang.Credits_ToolEff, "MIT", "https://github.com/JADERLINK");
            Row("RE4 ITM Tool", "JADERLINK", eLang.Credits_ToolItm, "MIT", "https://github.com/JADERLINK/RE4-ITM-TOOL");
            Row("RE4 ETM Tool", "JADERLINK", eLang.Credits_ToolEtm, "MIT", "https://github.com/JADERLINK/RE4-ETM-TOOL");
            Row("RE4 PMD Tool", "JADERLINK", eLang.Credits_ToolPmd, "MIT", "https://github.com/JADERLINK/RE4-2007-PMD-TOOL");
            Row("JADERLINK Model Viewer", "JADERLINK", eLang.Credits_ToolViewer, "MIT", "https://github.com/JADERLINK/JADERLINK_MODEL_VIEWER");
            Row("re4mdt", "emoose, Thief1987, Zatarita, JADERLINK", eLang.Credits_ToolMdt, null, "https://github.com/emoose/re4-research");
            Row("re4lfs", "emoose", eLang.Credits_ToolLfs, "BSD 3-Clause", "https://github.com/emoose/re4-research");
            EndCard();

            NewCard(Lang.GetText(eLang.Credits_GroupArticles), Accent, null);
            Row("Property Grid - Dynamic List ComboBox, Validation, and More", null, null, null, "https://www.codeproject.com/Articles/23242/Property-Grid-Dynamic-List-ComboBox-Validation-and");
            Row("Multiselect Treeview Implementation", null, null, null, "https://www.codeproject.com/Articles/20581/Multiselect-Treeview-Implementation");
            Row("Dynamic Properties for PropertyGrid", null, null, null, "https://www.codeproject.com/Articles/189521/Dynamic-Properties-for-PropertyGrid");
            Row("Customized Display of Collection Data in a PropertyGrid", null, null, null, "https://www.codeproject.com/Articles/4448/Customized-Display-of-Collection-Data-in-a-Propert");
            EndCard();

            NewCard(Lang.GetText(eLang.Credits_GroupFonts), Accent, null);
            Row("Inter", "The Inter Project Authors", null, "OFL 1.1", "https://github.com/rsms/inter");
            Row("JetBrains Mono", "The JetBrains Mono Project Authors", null, "OFL 1.1", "https://github.com/JetBrains/JetBrainsMono");
            Row("IBM Plex Sans Arabic", "IBM Corp.", null, "OFL 1.1", "https://github.com/IBM/plex");
            Row("Kawkab Mono", "Abdullah Arif", null, "OFL 1.1", "https://github.com/aiaf/kawkab-mono");
            Row("Tajawal", "Boutros International", null, "OFL 1.1", "https://github.com/googlefonts/tajawal");
            EndCard();
        }

        private void BuildLicenses()
        {
            var panel = new Panel { Dock = DockStyle.Fill, Visible = false };
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Licenses");
            string[] files = new string[0];
            try { files = Directory.GetFiles(folder).OrderBy(f => LicenseName(f) != "Re4QuadRemake").ThenBy(LicenseName, StringComparer.OrdinalIgnoreCase).ToArray(); }
            catch (Exception) { }

            var text = new RichTextBox { ReadOnly = true, BorderStyle = BorderStyle.None, DetectUrls = false, WordWrap = true, Font = AppFonts.JetBrainsMono(8.25F), Bounds = new Rectangle(220, 10, content.ClientSize.Width - 230, content.ClientSize.Height - 20) };
            var list = new PresetListBox(26, true, (g, bounds, item, selected) =>
                TextRenderer.DrawText(g, LicenseName((string)item), Font, Rectangle.Inflate(bounds, -8, 0), PresetUi.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis))
            { Bounds = new Rectangle(10, 10, 200, content.ClientSize.Height - 20), Font = AppFonts.Inter(8.25F) };
            list.Items.AddRange(files);
            list.SelectedIndexChanged += (s, e) =>
            {
                try { text.Text = ReadLicense((string)list.SelectedItem); }
                catch (Exception ex) { text.Text = ex.Message; }
            };
            panel.Controls.Add(list);
            panel.Controls.Add(text);
            content.Controls.Add(panel);
            built.Add(panel);
            colors.Add(new KeyValuePair<Control, Color>(text, PresetUi.Text));
            if (files.Length > 0) list.SelectedIndex = 0;
            else text.Text = Lang.GetText(eLang.Credits_NoLicenses);
        }

        private static string LicenseName(string file) { return Regex.Replace(Path.GetFileNameWithoutExtension(file), @"\s*LICENSE$", "", RegexOptions.IgnoreCase).Trim(); }

        private static string ReadLicense(string file)
        {
            string text = File.ReadAllText(file);
            if (Path.GetExtension(file).StartsWith(".htm", StringComparison.OrdinalIgnoreCase))
            {
                text = Regex.Replace(text, @"<(style|title|script)\b.*?</\1>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                text = Regex.Replace(text, @"\s+", " ");
                text = Regex.Replace(text, @"<li\b[^>]*>", "\n- ", RegexOptions.IgnoreCase);
                text = Regex.Replace(text, @"<(br|/p|/h\d|/div|/ul|/ol|/tr)\b[^>]*>", "\n", RegexOptions.IgnoreCase);
                text = System.Net.WebUtility.HtmlDecode(Regex.Replace(text, "<[^>]+>", ""));
                text = Regex.Replace(Regex.Replace(text, @"[ \t]*\n[ \t]*", "\n"), @"\n{3,}", "\n\n");
            }
            return text.Trim(' ', '\r', '\n', '?', '\uFEFF');
        }

        // ---------------------------------------------------------------- pieces of a page

        private void BuildHeader()
        {
            int width = ClientSize.Width - 2 * Side;
            Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            Controls.Add(NewLabel("Re4QuadRemake  " + v.ToString(3), 17F, FontStyle.Bold, PresetUi.Text, Side, 10, width));
            Controls.Add(NewLabel(Lang.GetText(eLang.Credits_By) + "  -  " + Lang.GetText(eLang.Credits_Tagline), 9F, FontStyle.Regular, PresetUi.Muted, Side, 48, width));
        }

        private void PaintPage(Graphics g, Rectangle bounds, object item, bool selected)
        {
            if (selected) using (var brush = new SolidBrush(DarkMode.AccentColor)) g.FillRectangle(brush, rtl ? bounds.Right - 4 : bounds.X, bounds.Y, 4, bounds.Height);
            TextRenderer.DrawText(g, (string)item, pages.Font, Rectangle.Inflate(bounds, -14, 0), selected ? PresetUi.Text : PresetUi.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left));
        }

        private void ShowPage(int index)
        {
            for (int i = 0; i < built.Count; i++) built[i].Visible = i == index;
            if (index >= 0) built[index].Focus(); // so the mouse wheel scrolls it
        }

        private void NewPage(eLang? intro = null)
        {
            page = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Visible = false };
            content.Controls.Add(page);
            built.Add(page);
            pageY = Gap;
            if (!intro.HasValue) return;
            Label label = NewLabel(Lang.GetText(intro.Value), 9F, FontStyle.Regular, PresetUi.Muted, Gap + 2, pageY, CardWidth - 4);
            page.Controls.Add(label);
            pageY = label.Bottom + 8;
        }

        // the room of the scroll bar is always kept
        private int CardWidth { get { return content.ClientSize.Width - 2 * Gap - SystemInformation.VerticalScrollBarWidth; } }

        private void NewCard(string title, Color color, string who)
        {
            card = new Panel { Location = new Point(Gap, pageY), Size = new Size(CardWidth, 10) };
            card.Paint += (s, e) =>
            {
                var c = (Control)s;
                using (var pen = new Pen(PresetUi.Line)) e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
                using (var brush = new SolidBrush(color)) e.Graphics.FillRectangle(brush, rtl ? c.Width - 3 : 0, 0, 3, c.Height);
            };
            page.Controls.Add(card);
            cardY = 10;
            Line(title, 11F, FontStyle.Bold, color);
            if (who == null) return;
            cardY -= 3;
            Line(who, 8.5F, FontStyle.Bold, PresetUi.Muted);
        }

        private void EndCard()
        {
            card.Height = cardY + 6;
            pageY = card.Bottom + Gap;
            page.AutoScrollMinSize = new Size(0, pageY); // the space under the last card
        }

        private void Entry(string name, string who, eLang text, params KeyValuePair<string, string>[] links)
        {
            NewCard(name, Accent, who);
            Body(text);
            Links(links);
            EndCard();
        }

        private Label Line(string text, float size, FontStyle style, Color color)
        {
            Label label = NewLabel(text, size, style, color, CardPad, cardY, card.Width - 2 * CardPad);
            card.Controls.Add(label);
            cardY = label.Bottom + 4;
            return label;
        }

        private void Body(eLang text) { Line(Lang.GetText(text), 9F, FontStyle.Regular, PresetUi.Text); }

        /// <summary>One library: the name opens its page, who made it and what it does are below.</summary>
        private void Row(string name, string who, eLang? use, string license, string url)
        {
            Label label = Line(name + (license == null ? "" : "  (" + license + ")"), 9F, FontStyle.Bold, PresetUi.Text);
            Font normal = label.Font, under = new Font(label.Font, label.Font.Style | FontStyle.Underline);
            label.Cursor = Cursors.Hand;
            label.Click += (s, e) => Open(url);
            label.MouseEnter += (s, e) => { label.Font = under; label.ForeColor = Accent; };
            label.MouseLeave += (s, e) => { label.Font = normal; label.ForeColor = PresetUi.Text; };
            string info = string.Join("  -  ", new[] { who, use.HasValue ? Lang.GetText(use.Value) : null }.Where(t => t != null));
            if (info.Length == 0) return;
            cardY -= 4;
            Line(info, 8.25F, FontStyle.Regular, PresetUi.Muted);
            cardY += 3;
        }

        private static KeyValuePair<string, string> Link(string text, string url) { return new KeyValuePair<string, string>(text, url); }
        private static KeyValuePair<string, string> Link(eLang text, string url) { return Link(Lang.GetText(text), url); }

        private void Links(params KeyValuePair<string, string>[] links)
        {
            if (links.Length == 0) return;
            Flow(links.Select(link =>
            {
                var button = PresetUi.NewButton(link.Key, 60, (s, e) => Open(link.Value));
                button.Font = AppFonts.Inter(8.25F, FontStyle.Bold);
                button.Size = new Size(TextRenderer.MeasureText(link.Key, button.Font).Width + 24, 26);
                return (Control)button;
            }));
        }

        private void Names(params string[] names)
        {
            Flow(names.Select(name =>
            {
                Font font = AppFonts.Inter(9F, FontStyle.Bold);
                var label = new Label { Text = name, Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, BorderStyle = BorderStyle.FixedSingle, UseMnemonic = false, Size = new Size(TextRenderer.MeasureText(name, font).Width + 20, 28) };
                colors.Add(new KeyValuePair<Control, Color>(label, PresetUi.Text));
                return (Control)label;
            }));
        }

        /// <summary>Side by side, in as many lines as needed; from the right in Arabic.</summary>
        private void Flow(IEnumerable<Control> items)
        {
            int x = CardPad, height = 0;
            cardY += 2;
            foreach (Control c in items)
            {
                if (x > CardPad && x + c.Width > card.Width - CardPad) { x = CardPad; cardY += height + 6; }
                c.Location = new Point(rtl ? card.Width - x - c.Width : x, cardY);
                card.Controls.Add(c);
                x += c.Width + 6;
                height = c.Height;
            }
            cardY += height + 6;
        }

        private Label NewLabel(string text, float size, FontStyle style, Color color, int x, int y, int width)
        {
            Font font = AppFonts.Inter(size, style);
            var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | (rtl ? TextFormatFlags.RightToLeft : TextFormatFlags.Default);
            int height = TextRenderer.MeasureText(text, font, new Size(width - 8, 0), flags).Height + 4;
            var label = new TextLabel(flags | (rtl ? TextFormatFlags.Right : TextFormatFlags.Left)) { Text = text, Font = font, AutoSize = false, Bounds = new Rectangle(x, y, width, height) };
            colors.Add(new KeyValuePair<Control, Color>(label, color));
            return label;
        }

        /// <summary>Paints its own text: the side that RightToLeft puts it on is not the same in .NET and in Mono (Wine).</summary>
        private sealed class TextLabel : Label
        {
            private readonly TextFormatFlags flags;
            public TextLabel(TextFormatFlags flags) { this.flags = flags; }
            protected override void OnPaint(PaintEventArgs e) { TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 1, Width, Height - 1), ForeColor, flags); }
        }

        private static void Open(string url)
        {
            // explorer.exe opens the default browser under Windows and under Wine / Winlator
            try { System.Diagnostics.Process.Start("explorer.exe", url); } catch (Exception) { }
        }
    }
}
