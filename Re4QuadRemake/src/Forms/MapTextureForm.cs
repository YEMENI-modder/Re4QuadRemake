using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Map;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>The images of the map: the pack file (add, replace, export, save) and the choice of a texture for a material.</summary>
    internal sealed class MapTextureForm : Form
    {
        private const int Thumb = 64;

        private readonly File_SMD_Group file;
        private readonly bool choose;
        private readonly PresetListBox list;
        private readonly Label labelPack;
        private readonly FlowLayoutPanel bar;
        private readonly PowerLib.WinForms.Controls.XButton buttonUse, buttonReplace, buttonExport, buttonSave;
        private Dictionary<string, int> users = new Dictionary<string, int>();

        /// <summary>The chosen image. Its number in the materials comes from MapTools.TextureNumber.</summary>
        public SmdTexture Chosen { get; private set; }

        public MapTextureForm(File_SMD_Group file, bool choose, SmdTexture current)
        {
            this.file = file;
            this.choose = choose;
            Text = Lang.GetText(choose ? eLang.MapTextureChoose : eLang.MapTextures);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = AppFonts.Inter(8.25F);
            ClientSize = new Size(560, 520);
            MinimumSize = new Size(420, 320);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

            labelPack = new Label { Dock = DockStyle.Top, Height = 34, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 10, 0), AutoEllipsis = true };
            bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6), MinimumSize = new Size(0, 46) };
            list = new PresetListBox(Thumb + 12, true, PaintRow) { Dock = DockStyle.Fill };
            list.SelectedIndexChanged += (s, e) => UpdateButtons();
            list.DoubleClick += (s, e) => { if (choose) Use(); };

            Func<eLang, int, EventHandler, PowerLib.WinForms.Controls.XButton> add = (text, width, click) => { var b = PresetUi.NewButton(Lang.GetText(text), width, click); bar.Controls.Add(b); return b; };
            if (choose) buttonUse = add(eLang.MapTextureUse, 90, (s, e) => Use());
            add(eLang.MapTextureAdd, 90, (s, e) => Try(AddImages));
            buttonReplace = add(eLang.MapTextureReplace, 90, (s, e) => Try(ReplaceImage));
            buttonExport = add(eLang.MapTextureExport, 90, (s, e) => Try(ExportImage));
            buttonSave = add(eLang.MapTextureSavePack, 100, (s, e) => { SavePack(this, false); Fill(null); });
            add(eLang.MapTextureSavePackAs, 100, (s, e) => { SavePack(this, true); Fill(null); });
            add(eLang.MapTextureOpenPack, 100, (s, e) => Try(OpenPack));

            Controls.Add(list);
            Controls.Add(bar);
            Controls.Add(labelPack);
            PresetUi.ApplyTheme(this);
            Shown += (s, e) =>
            {
                Try(() => MapTools.EditablePack(file));
                Fill(current ?? new SmdTexture { PackId = file.MainPackId });
            };
        }

        private void Try(Action action)
        {
            try { action(); }
            catch (Exception ex) when (ex is MapException || ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is OutOfMemoryException) { MessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private static TexturePack Pack { get { return MapTextures.Pack; } }

        /// <summary>Every image of the pack, then the textures that the materials take from other packs.</summary>
        private void Fill(SmdTexture select)
        {
            if (select == null) select = list.SelectedItem as SmdTexture;
            List<SmdTexture> textures = file.TextureLists.SelectMany(l => l).ToList();
            users = new Dictionary<string, int>();
            List<SmdTexture> first = file.TextureLists.Count == 0 ? new List<SmdTexture>() : file.TextureLists[0];
            foreach (SmdModel model in file.Models)
            {
                SmdMesh mesh = SmdEditor.MeshOf(model);
                if (mesh == null) continue;
                foreach (string name in mesh.Parts.SelectMany(p => p.TextureSlots().Select(s => (int)p.Material[s])).Where(n => n < first.Count).Select(n => first[n].ToString()).Distinct())
                {
                    int n;
                    users.TryGetValue(name, out n);
                    users[name] = n + 1;
                }
            }
            list.BeginUpdate();
            list.Items.Clear();
            if (Pack != null)
            {
                var known = textures.Where(t => t.PackId == Pack.Id).GroupBy(t => t.ImageId).ToDictionary(g => g.Key, g => g.First());
                for (int i = 0; i < Pack.Images.Count; i++)
                {
                    if (Pack.Images[i] == null) continue;
                    SmdTexture texture;
                    if (!known.TryGetValue((uint)i, out texture)) texture = new SmdTexture { PackId = Pack.Id, ImageId = (uint)i };
                    list.Items.Add(texture);
                }
            }
            foreach (var group in textures.Where(t => Pack == null || t.PackId != Pack.Id).GroupBy(t => t.ToString())) list.Items.Add(group.First());
            list.EndUpdate();
            if (select != null)
            {
                int at = list.Items.Cast<SmdTexture>().ToList().FindIndex(t => t.ToString() == select.ToString());
                if (at >= 0) list.SelectedIndex = at;
            }
            labelPack.Text = Pack == null ? Lang.GetText(eLang.MapTextureNoPack) : (Pack.Changed ? "* " : "") + TexturePack.FileName(Pack.Id) + "   " + (Pack.Path ?? Lang.GetText(eLang.MapTextureNotSaved));
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            var texture = list.SelectedItem as SmdTexture;
            bool own = texture != null && Pack != null && texture.PackId == Pack.Id;
            if (buttonUse != null) buttonUse.Enabled = texture != null;
            buttonReplace.Enabled = own;
            buttonExport.Enabled = texture != null;
            buttonSave.Enabled = Pack != null && (Pack.Changed || Pack.Path == null);
            foreach (var b in bar.Controls.OfType<PowerLib.WinForms.Controls.XButton>()) PresetUi.StyleButton(b, b == (buttonUse ?? buttonSave));
        }

        private void PaintRow(Graphics g, Rectangle bounds, object item, bool selected)
        {
            var texture = (SmdTexture)item;
            Bitmap picture = MapTextures.Picture(texture, 128);
            var box = new Rectangle(8, 6, Thumb, Thumb);
            using (var back = new SolidBrush(Color.FromArgb(60, 60, 66))) g.FillRectangle(back, box);
            if (picture != null)
            {
                float scale = Math.Min((float)Thumb / picture.Width, (float)Thumb / picture.Height);
                g.DrawImage(picture, box.X + (Thumb - picture.Width * scale) / 2, box.Y + (Thumb - picture.Height * scale) / 2, picture.Width * scale, picture.Height * scale);
            }
            byte[] bytes = MapTextures.Bytes(texture);
            int count;
            users.TryGetValue(texture.ToString(), out count);
            Size size = TexturePack.SizeOf(bytes);
            string kind = bytes == null ? Lang.GetText(eLang.MapTextureMissing) : size.Width + " x " + size.Height + "   " + (TexturePack.IsDds(bytes) ? "DDS" : "TGA") + "   " + (bytes.Length / 1024) + " KB";
            int left = Thumb + 20, width = bounds.Width - left - 8;
            PresetUi.DrawLine(g, texture.ToString(), Font, new Rectangle(left, 10, width, 18), PresetUi.Text);
            PresetUi.DrawLine(g, kind, Font, new Rectangle(left, 29, width, 18), bytes == null ? PresetUi.Warning : PresetUi.Muted);
            PresetUi.DrawLine(g, string.Format(Lang.GetText(eLang.MapTextureUsers), count), Font, new Rectangle(left, 48, width, 18), PresetUi.Muted);
            using (var line = new Pen(PresetUi.Line)) g.DrawLine(line, 0, bounds.Height - 1, bounds.Width, bounds.Height - 1);
        }

        private void Use()
        {
            Chosen = list.SelectedItem as SmdTexture;
            if (Chosen == null) return;
            if (MapTextures.Bytes(Chosen) != null)
            {
                Size size = TexturePack.SizeOf(MapTextures.Bytes(Chosen));
                if (Chosen.Width == 1 && Chosen.Height == 1) { Chosen.Width = (ushort)size.Width; Chosen.Height = (ushort)size.Height; }
            }
            DialogResult = DialogResult.OK;
        }

        private const string ImageFilter = "Images|*.dds;*.tga;*.png;*.jpg;*.jpeg;*.bmp|All files|*.*";

        private void AddImages()
        {
            using (var dialog = new OpenFileDialog { Filter = ImageFilter, Multiselect = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                TexturePack pack = MapTools.EditablePack(file);
                int number = -1;
                try { foreach (string path in dialog.FileNames) number = pack.Add(TexturePack.FromFile(path)); }
                finally { MapTextures.Forget(); if (number >= 0) Fill(new SmdTexture { PackId = pack.Id, ImageId = (uint)number }); }
            }
        }

        private void ReplaceImage()
        {
            var texture = (SmdTexture)list.SelectedItem;
            using (var dialog = new OpenFileDialog { Filter = ImageFilter })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Pack.Images[(int)texture.ImageId] = new TexturePack.Entry(TexturePack.FromFile(dialog.FileName));
                Pack.Changed = true;
                MapTextures.Forget();
                Fill(texture);
            }
        }

        private void ExportImage()
        {
            var texture = (SmdTexture)list.SelectedItem;
            byte[] bytes = MapTextures.Bytes(texture);
            if (bytes == null) return;
            string own = TexturePack.IsDds(bytes) ? "dds" : "tga";
            using (var dialog = new SaveFileDialog { Filter = "PNG|*.png|" + own.ToUpperInvariant() + "|*." + own, FileName = texture.PackId.ToString("X8") + "_" + texture.ImageId.ToString("D4") })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (dialog.FileName.EndsWith("." + own, StringComparison.OrdinalIgnoreCase)) { File.WriteAllBytes(dialog.FileName, bytes); return; }
                using (Bitmap picture = TexturePack.ToBitmap(bytes)) if (picture != null) picture.Save(dialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        private void OpenPack()
        {
            if (!MayLeavePack(this)) return;
            using (var dialog = new OpenFileDialog { Filter = "PACK|*.pack;*.lfs|All files|*.*" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                TexturePack pack;
                try { pack = TexturePack.Load(dialog.FileName); }
                catch (Exception ex) { throw new MapException(eLang.MapErrorPackRead, dialog.FileName, ex.Message); }
                MapTextures.SetPack(pack);
                Fill(null);
            }
        }

        /// <summary>Asks about a changed pack before it is closed. False = stay.</summary>
        public static bool MayLeavePack(IWin32Window owner)
        {
            if (Pack == null || !Pack.Changed) return true;
            DialogResult answer = MessageBox.Show(string.Format(Lang.GetText(eLang.MapPackChanged), TexturePack.FileName(Pack.Id)), Lang.GetText(eLang.MapTextures), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            return answer == DialogResult.No || answer == DialogResult.Yes && SavePack(owner, false);
        }

        public static bool SavePack(IWin32Window owner, bool ask)
        {
            if (Pack == null) return false;
            string path = Pack.Path;
            if (ask || path == null)
            {
                using (var dialog = new SaveFileDialog { Filter = "PACK|*.pack|PACK LFS|*.lfs", FileName = TexturePack.FileName(Pack.Id) })
                {
                    if (path != null && path.EndsWith(".lfs", StringComparison.OrdinalIgnoreCase)) { dialog.FilterIndex = 2; dialog.FileName += ".lfs"; }
                    string folder = path != null ? Path.GetDirectoryName(path) : string.IsNullOrEmpty(Globals.DirectoryUHDRE4) ? null : Path.Combine(Globals.DirectoryUHDRE4, "BIO4", "ImagePackHD");
                    if (folder != null && Directory.Exists(folder)) dialog.InitialDirectory = folder;
                    if (dialog.ShowDialog(owner) != DialogResult.OK) return false;
                    path = dialog.FileName;
                }
            }
            try
            {
                Pack.SaveTo(path);
                TexturePack saved = TexturePack.Load(path); // the images are read from the new file from now on
                OpenMaps.ReplacePack(Pack, saved);
                MapTextures.SetPack(saved);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Lang.GetText(eLang.MapPackNotSaved), path, ex.Message), Lang.GetText(eLang.MapTextures), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
