using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using System.Drawing.Imaging;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL;

namespace Re4QuadExtremeEditor.src.Class
{
    public static class Texture // baseado em https://github.com/opentk/LearnOpenTK/blob/master/Common/Texture.cs
    {
        public static int GetTextureIdGL(Bitmap bitmap) 
        {
            int ID = GL.GenTexture();

            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, ID);
            //LOAD FILE
            BitmapData imageData = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, imageData.Width, imageData.Height, 0, OpenTK.Graphics.OpenGL.PixelFormat.Bgra, PixelType.UnsignedByte, imageData.Scan0);
            bitmap.UnlockBits(imageData);

            SetParameters();
            return ID;
        }

        /// <summary>Filter and wrap of the texture that is bound.</summary>
        internal static void SetParameters()
        {
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);

            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);
        }

        private static bool anisoChecked = false;
        private static float maxAnisotropy = 0f;

        /// <summary>Highest anisotropic filtering level the GPU supports (0 = not supported). Queried once.</summary>
        private static float GetMaxAnisotropy()
        {
            if (!anisoChecked)
            {
                anisoChecked = true;
                try
                {
                    string extensions = GL.GetString(StringName.Extensions);
                    if (extensions != null && extensions.Contains("GL_EXT_texture_filter_anisotropic"))
                    {
                        maxAnisotropy = GL.GetFloat((GetPName)ExtTextureFilterAnisotropic.MaxTextureMaxAnisotropyExt);
                    }
                }
                catch (Exception) { maxAnisotropy = 0f; }
                GL.GetError(); // clear a possible GL error left by the queries above
            }
            return maxAnisotropy;
        }

        /// <summary>
        /// Same as GetTextureIdGL, but smooth for room/map textures (SMD and Xscar): uses linear filtering (no mipmaps)
        /// and the best anisotropic filtering the GPU has, so distant walls and
        /// floors seen at grazing angles stay clean instead of shimmering / looking pixelated.
        /// </summary>
        public static int GetTextureIdGLSmooth(Bitmap bitmap)
        {
            int ID = GL.GenTexture();

            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, ID);
            BitmapData imageData = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, imageData.Width, imageData.Height, 0, OpenTK.Graphics.OpenGL.PixelFormat.Bgra, PixelType.UnsignedByte, imageData.Scan0);
            bitmap.UnlockBits(imageData);

            // No mipmaps: plain linear filtering (the mip chain was removed on request).
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);

            float aniso = GetMaxAnisotropy();
            if (aniso > 1f)
            {
                GL.TexParameter(TextureTarget.Texture2D, (TextureParameterName)ExtTextureFilterAnisotropic.TextureMaxAnisotropyExt, aniso);
            }

            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);

            return ID;
        }

        /// <summary>
        /// Se bitmap.Width ou bitmap.Height for maior que maxDimension, retorna uma cópia
        /// redimensionada mantendo a proporção (o maior lado vira maxDimension); caso
        /// contrário retorna o próprio bitmap sem modificar. Usado antes de GetTextureIdGL
        /// para pacotes de textura HD (ex: ImagePackHD com HD Texture Project) cujas texturas
        /// enormes (4K+) causam travamento perceptível ao carregar vários itens/EFFs de uma
        /// vez (decodificação + upload pro GL de cada uma). O bitmap original é descartado
        /// (Dispose) quando é substituído pela versão redimensionada, já que ninguém mais
        /// precisa dele depois — só o chamador deve evitar usar a referência antiga depois
        /// da chamada.
        /// </summary>
        public static Bitmap DownscaleIfNeeded(Bitmap bitmap, int maxDimension)
        {
            if (bitmap == null)
            {
                return null;
            }

            if (bitmap.Width <= maxDimension && bitmap.Height <= maxDimension)
            {
                return bitmap;
            }

            float scale = (float)maxDimension / Math.Max(bitmap.Width, bitmap.Height);
            int newWidth = Math.Max(1, (int)Math.Round(bitmap.Width * scale));
            int newHeight = Math.Max(1, (int)Math.Round(bitmap.Height * scale));

            Bitmap resized = new Bitmap(newWidth, newHeight, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(resized))
            {
                g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                g.DrawImage(bitmap, 0, 0, newWidth, newHeight);
            }

            bitmap.Dispose();
            return resized;
        }

    }
}
