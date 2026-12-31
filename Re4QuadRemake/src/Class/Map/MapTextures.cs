using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>
    /// The images of the materials of a map: from the pack that is open in the texture window, otherwise from the folder of the game.
    /// Kept as GL textures (with the opacity map already in the alpha channel) and as pictures for the windows.
    /// </summary>
    internal static class MapTextures
    {
        private const int MaxSize = 1024; // a map uses many at once

        /// <summary>The pack that is edited, or null.</summary>
        public static TexturePack Pack { get; private set; }
        /// <summary>Goes up when an image changed.</summary>
        public static int Revision { get; private set; }

        private static readonly Dictionary<string, int> loaded = new Dictionary<string, int>();
        private static readonly Dictionary<uint, TexturePack> others = new Dictionary<uint, TexturePack>();
        private static readonly Dictionary<string, Bitmap> pictures = new Dictionary<string, Bitmap>();
        private static readonly List<int> unused = new List<int>();

        public static void SetPack(TexturePack pack)
        {
            if (Pack != null && Pack != pack && !OpenMaps.PackIsWaiting(Pack)) Pack.Dispose();
            Pack = pack;
            Forget();
        }

        /// <summary>After a change of an image: everything is read again. The GL textures go in the next frame (Clean).</summary>
        public static void Forget()
        {
            unused.AddRange(loaded.Values.Where(id => id > 0));
            loaded.Clear();
            foreach (TexturePack p in others.Values) if (p != null) p.Dispose();
            others.Clear();
            foreach (TexturePack p in fallbacks.Values) if (p != null) p.Dispose();
            fallbacks.Clear();
            foreach (Bitmap b in pictures.Values) if (b != null) b.Dispose();
            pictures.Clear();
            Revision++;
        }

        /// <summary>Needs the GL context.</summary>
        public static void Clean()
        {
            foreach (int id in unused) GL.DeleteTexture(id);
            unused.Clear();
        }

        /// <summary>The bytes of an image, or null.</summary>
        public static byte[] Bytes(SmdTexture texture)
        {
            byte[] image = Read(PackOf(texture.PackId), texture.ImageId);
            if (image != null) return image;
            foreach (string path in PackFiles.Fallbacks(texture.PackId))
            {
                TexturePack pack;
                if (!fallbacks.TryGetValue(path, out pack))
                {
                    try { pack = TexturePack.Load(path); }
                    catch (Exception) { }
                    fallbacks.Add(path, pack);
                }
                image = Read(pack, texture.ImageId);
                if (image != null) return image;
            }
            return null;
        }

        private static readonly Dictionary<string, TexturePack> fallbacks = new Dictionary<string, TexturePack>(StringComparer.OrdinalIgnoreCase);

        private static byte[] Read(TexturePack pack, uint image)
        {
            if (pack == null || image >= pack.Images.Count) return null;
            TexturePack.Entry entry = pack.Images[(int)image];
            try { return entry == null ? null : entry.Read(); }
            catch (Exception) { return null; }
        }

        public static TexturePack PackOf(uint id)
        {
            if (Pack != null && Pack.Id == id) return Pack;
            TexturePack pack = OpenMaps.WaitingPack(id);
            if (pack != null) return pack;
            if (others.TryGetValue(id, out pack)) return pack;
            try
            {
                string path = ItmModels.ResolveImagePackHDFile(id);
                if (path != null) pack = TexturePack.Load(path);
            }
            catch (Exception) { }
            others.Add(id, pack);
            return pack;
        }

        /// <summary>A picture for the windows (kept here, do not dispose it), at most this many pixels wide or high. Null when there is none.</summary>
        public static Bitmap Picture(SmdTexture texture, int size)
        {
            string key = texture + "|" + size;
            Bitmap picture;
            if (pictures.TryGetValue(key, out picture)) return picture;
            byte[] bytes = Bytes(texture);
            return pictures[key] = bytes == null ? null : Texture.DownscaleIfNeeded(TexturePack.ToBitmap(bytes), size);
        }

        /// <summary>GL texture of a material, -1 when its image is not there.</summary>
        public static int Get(SmdPart part, List<SmdTexture> list)
        {
            int diffuse = part.Material[SmdPart.Diffuse], opacity = (part.Material[SmdPart.Flag] & SmdPart.FlagOpacity) != 0 ? part.Material[SmdPart.Opacity] : 255;
            if (diffuse >= list.Count) return -1;
            SmdTexture color = list[diffuse], alpha = opacity < list.Count ? list[opacity] : null;
            string key = color + "|" + alpha;
            int id;
            if (loaded.TryGetValue(key, out id)) return id;
            id = -1;
            try
            {
                byte[] bytes = Bytes(color);
                if (bytes != null)
                {
                    byte[] mask = alpha == null ? null : Bytes(alpha);
                    if (mask == null && TexturePack.IsDds(bytes)) using (var stream = new System.IO.MemoryStream(bytes)) id = DdsTexture.Load(stream, 0, bytes.Length, MaxSize);
                    if (id <= 0)
                    {
                        using (Bitmap picture = Texture.DownscaleIfNeeded(TexturePack.ToBitmap(bytes), MaxSize))
                        {
                            if (picture == null) id = -1;
                            else if (mask == null) id = Texture.GetTextureIdGL(picture);
                            else using (Bitmap both = WithAlpha(picture, mask)) id = Texture.GetTextureIdGL(both);
                        }
                    }
                }
            }
            catch (Exception) { id = -1; }
            loaded[key] = id;
            return id;
        }

        private static Bitmap WithAlpha(Bitmap picture, byte[] mask)
        {
            byte[] pixels = DxtEncoder.Pixels(picture);
            using (Bitmap raw = TexturePack.ToBitmap(mask))
            {
                if (raw != null)
                {
                    using (var sized = new Bitmap(picture.Width, picture.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(sized))
                        {
                            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                            g.DrawImage(raw, new Rectangle(0, 0, sized.Width, sized.Height));
                        }
                        byte[] alpha = DxtEncoder.Pixels(sized);
                        for (int i = 3; i < pixels.Length; i += 4) pixels[i] = alpha[i];
                    }
                }
            }
            var result = new Bitmap(picture.Width, picture.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var data = result.LockBits(new Rectangle(0, 0, result.Width, result.Height), System.Drawing.Imaging.ImageLockMode.WriteOnly, result.PixelFormat);
            for (int y = 0; y < result.Height; y++) System.Runtime.InteropServices.Marshal.Copy(pixels, y * result.Width * 4, IntPtr.Add(data.Scan0, y * data.Stride), result.Width * 4);
            result.UnlockBits(data);
            return result;
        }
    }
}
