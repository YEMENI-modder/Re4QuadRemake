using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Central font factory. Inter, JetBrains Mono, IBM Plex Sans Arabic and
    /// KawkabMono are embedded in the .exe (third_party/... files added as EmbeddedResource
    /// in the .csproj) and loaded into PrivateFontCollections, then Fonts are built straight
    /// from those FontFamily objects. Nothing here depends on the fonts being installed in
    /// Windows/Wine/Winlator, and nothing resolves a font by name, so there is no name-lookup
    /// compatibility problem.
    ///
    /// Each embedded file is a single weight (Inter Bold, JetBrains Mono NL SemiBold, IBM Plex
    /// Sans Arabic Bold, KawkabMono Bold). GDI+ throws if a Font is requested in
    /// a style the family does not have (e.g. Regular from a Bold-only family), so every Font
    /// is built through TryFromFamily, which falls back to whichever face the family actually
    /// has.
    ///
    /// Arabic mode (Globals.BackupConfigs.LangID == "Arabic"): Inter(...) transparently returns
    /// IBM Plex Sans Arabic and JetBrainsMono(...) returns KawkabMono, so the whole UI uses
    /// fonts that actually contain Arabic glyphs (Inter / JetBrains Mono have none and show
    /// empty rectangles). This is checked once per call directly against LangID - no text
    /// inspection needed, since in Arabic mode the whole UI language is Arabic.
    ///
    /// Every method here is non-throwing: on any failure it falls back to a by-name Font.
    /// </summary>
    public static class AppFonts
    {
        // Matched with EndsWith against the manifest resource names.
        private const string InterResource = "Inter-Bold.ttf";
        private const string MonoResource = "JetBrainsMonoNL-SemiBold.ttf";
        private const string ArabicResource = "IBMPlexSansArabic-Bold.ttf";
        private const string KawkabMonoResource = "KawkabMono-Bold.ttf";

        private static readonly object sync = new object();
        private static readonly Dictionary<string, FontFamily> familyCache = new Dictionary<string, FontFamily>();

        // GDI+ can keep pointing at the buffer passed to AddMemoryFont, so both the collections
        // and the unmanaged buffers are kept alive for the whole process on purpose (~0.9 MB).
        private static readonly List<PrivateFontCollection> keepAliveCollections = new List<PrivateFontCollection>();
        private static readonly List<IntPtr> keepAliveBuffers = new List<IntPtr>();

        public static FontFamily InterFamily { get { return GetFamily(InterResource); } }
        public static FontFamily MonoFamily { get { return GetFamily(MonoResource); } }
        public static FontFamily ArabicFamily { get { return GetFamily(ArabicResource); } }
        public static FontFamily KawkabMonoFamily { get { return GetFamily(KawkabMonoResource); } }

        /// <summary>
        /// True only while Globals.BackupConfigs.LangID == "Arabic".
        /// </summary>
        private static bool IsArabicMode()
        {
            return Globals.BackupConfigs != null
                && string.Equals(Globals.BackupConfigs.LangID, "Arabic", StringComparison.OrdinalIgnoreCase);
        }

        // Same argument shapes as the System.Drawing.Font constructors the code base used:
        // (size), (size, style), (size, style, unit, gdiCharSet).

        public static Font Inter(float size)
        {
            return Inter(size, FontStyle.Regular, GraphicsUnit.Point, 1);
        }

        public static Font Inter(float size, FontStyle style)
        {
            return Inter(size, style, GraphicsUnit.Point, 1);
        }

        public static Font Inter(float size, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
        {
            if (IsArabicMode())
            {
                return Build(ArabicFamily, "IBM Plex Sans Arabic", size, style, unit, gdiCharSet);
            }
            return Build(InterFamily, "Inter", size, style, unit, gdiCharSet);
        }

        /// <summary>
        /// Font for TreeView nodes: JetBrains Mono, or KawkabMono in Arabic mode (it has Arabic
        /// glyphs, so translated node names do not show as empty rectangles).
        /// </summary>
        public static Font TreeFont(float size, FontStyle style)
        {
            return JetBrainsMono(size, style);
        }

        public static Font JetBrainsMono(float size)
        {
            return JetBrainsMono(size, FontStyle.Regular, GraphicsUnit.Point, 1);
        }

        public static Font JetBrainsMono(float size, FontStyle style)
        {
            return JetBrainsMono(size, style, GraphicsUnit.Point, 1);
        }

        public static Font JetBrainsMono(float size, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
        {
            if (IsArabicMode())
            {
                return Build(KawkabMonoFamily, "KawkabMono", size, style, unit, gdiCharSet);
            }
            return Build(MonoFamily, "JetBrains Mono", size, style, unit, gdiCharSet);
        }

        /// <summary>
        /// Style-safe replacement for new Font(family, size, style): never throws because the
        /// family lacks the requested style, and never returns null.
        /// </summary>
        public static Font FromFamily(FontFamily family, float size, FontStyle style)
        {
            return FromFamily(family, size, style, GraphicsUnit.Point, 1);
        }

        public static Font FromFamily(FontFamily family, float size, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
        {
            Font font = TryFromFamily(family, size, style, unit, gdiCharSet);
            if (font != null)
            {
                return font;
            }
            return new Font(FontFamily.GenericSansSerif, size, FontStyle.Regular, unit, gdiCharSet);
        }

        /// <summary>
        /// Style-safe replacement for new Font(prototype, newStyle), which throws when the
        /// prototype's family does not have newStyle (e.g. Regular on a Bold-only family).
        /// </summary>
        public static Font WithStyle(Font prototype, FontStyle style)
        {
            return FromFamily(prototype.FontFamily, prototype.Size, style, prototype.Unit, prototype.GdiCharSet);
        }

        private static Font Build(FontFamily family, string fallbackName, float size, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
        {
            Font font = TryFromFamily(family, size, style, unit, gdiCharSet);
            if (font != null)
            {
                return font;
            }
            // Embedded font missing/unloadable: old behavior (resolve by name).
            return new Font(fallbackName, size, style, unit, gdiCharSet);
        }

        private static Font TryFromFamily(FontFamily family, float size, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
        {
            if (family == null)
            {
                return null;
            }

            // Underline/Strikeout are simulated by GDI+ and always available; only the
            // Bold/Italic combination has to exist as a real face in the family.
            FontStyle extras = style & (FontStyle.Underline | FontStyle.Strikeout);
            FontStyle wanted = style & (FontStyle.Bold | FontStyle.Italic);

            List<FontStyle> order = new List<FontStyle>();
            order.Add(wanted);
            if (!order.Contains(FontStyle.Regular)) order.Add(FontStyle.Regular);
            if (!order.Contains(FontStyle.Bold)) order.Add(FontStyle.Bold);
            if (!order.Contains(FontStyle.Italic)) order.Add(FontStyle.Italic);
            if (!order.Contains(FontStyle.Bold | FontStyle.Italic)) order.Add(FontStyle.Bold | FontStyle.Italic);

            // Pass 1: only faces the family reports as available.
            foreach (FontStyle candidate in order)
            {
                try
                {
                    if (family.IsStyleAvailable(candidate))
                    {
                        return new Font(family, size, candidate | extras, unit, gdiCharSet);
                    }
                }
                catch (Exception)
                {
                }
            }

            // Pass 2: IsStyleAvailable can misreport on some GDI+ implementations - just try each.
            foreach (FontStyle candidate in order)
            {
                try
                {
                    return new Font(family, size, candidate | extras, unit, gdiCharSet);
                }
                catch (Exception)
                {
                }
            }

            return null;
        }

        private static FontFamily GetFamily(string resourceSuffix)
        {
            lock (sync)
            {
                FontFamily cached;
                if (familyCache.TryGetValue(resourceSuffix, out cached))
                {
                    return cached;
                }

                FontFamily loaded = LoadFamily(resourceSuffix);
                familyCache[resourceSuffix] = loaded; // null is cached too: no repeated failing loads
                return loaded;
            }
        }

        private static FontFamily LoadFamily(string resourceSuffix)
        {
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                string resourceName = null;
                foreach (string name in assembly.GetManifestResourceNames())
                {
                    if (name.EndsWith(resourceSuffix, StringComparison.OrdinalIgnoreCase))
                    {
                        resourceName = name;
                        break;
                    }
                }

                if (resourceName == null)
                {
                    return null;
                }

                byte[] data;
                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                    {
                        return null;
                    }

                    data = new byte[stream.Length];
                    int total = 0;
                    while (total < data.Length)
                    {
                        int read = stream.Read(data, total, data.Length - total);
                        if (read <= 0)
                        {
                            break;
                        }
                        total += read;
                    }

                    if (total != data.Length)
                    {
                        return null;
                    }
                }

                IntPtr buffer = Marshal.AllocCoTaskMem(data.Length);
                Marshal.Copy(data, 0, buffer, data.Length);

                // One collection per file, so Families[0] is unambiguously that file's family.
                PrivateFontCollection collection = new PrivateFontCollection();
                collection.AddMemoryFont(buffer, data.Length);

                if (collection.Families.Length == 0)
                {
                    collection.Dispose();
                    Marshal.FreeCoTaskMem(buffer);
                    return null;
                }

                keepAliveCollections.Add(collection);
                keepAliveBuffers.Add(buffer);
                return collection.Families[0];
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
