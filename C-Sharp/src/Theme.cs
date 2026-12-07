// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.12
// File: src/Theme.cs
//
// Fonts and sizes.
//
// The reference is a web page, so every size in it is a CSS pixel. WinForms
// fonts are measured in points, and at the standard 96 dots per inch one point
// is 1 and one third pixels. So every size below is the reference pixel size
// multiplied by 0.75, which keeps the C# window looking like the web page.
//
// The reference asks for IBM Plex Mono and IBM Plex Sans and then falls back to
// what the machine has. Nothing can be installed here, so Pick() walks the same
// kind of fallback list and takes the first family that is actually present.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;

namespace DecimalTimeCalculator
{
    internal static class Theme
    {
        private static string _sansName;
        private static string _monoName;

        private static readonly Dictionary<string, Font> _cache =
            new Dictionary<string, Font>(StringComparer.Ordinal);
        private static readonly object _cacheLock = new object();

        /// <summary>Converts a reference CSS pixel size into a WinForms point size.</summary>
        public static float Pt(double cssPixels)
        {
            return (float)(cssPixels * 0.75);
        }

        public static string SansName
        {
            get
            {
                if (_sansName == null)
                {
                    _sansName = Pick(new[] { "IBM Plex Sans", "Segoe UI", "Tahoma" }, "Microsoft Sans Serif");
                }
                return _sansName;
            }
        }

        public static string MonoName
        {
            get
            {
                if (_monoName == null)
                {
                    _monoName = Pick(new[] { "IBM Plex Mono", "Consolas", "Lucida Console" }, "Courier New");
                }
                return _monoName;
            }
        }

        public static Font Sans(double cssPixels)
        {
            return Get(SansName, cssPixels, FontStyle.Regular);
        }

        public static Font SansBold(double cssPixels)
        {
            return Get(SansName, cssPixels, FontStyle.Bold);
        }

        public static Font SansUnderline(double cssPixels)
        {
            return Get(SansName, cssPixels, FontStyle.Underline);
        }

        public static Font Mono(double cssPixels)
        {
            return Get(MonoName, cssPixels, FontStyle.Regular);
        }

        public static Font MonoBold(double cssPixels)
        {
            return Get(MonoName, cssPixels, FontStyle.Bold);
        }

        /// <summary>
        /// Hands out a SHARED font for a family, size and style, making it the
        /// first time it is asked for.
        ///
        /// A Font holds a GDI handle and is IDisposable, and Control.Dispose
        /// does NOT dispose the font assigned to Control.Font - the framework
        /// leaves that to whoever owns it, because one font is usually shared
        /// between controls. Nothing in this program disposed one, and the two
        /// Help dialogs are built afresh on every menu click: the reference
        /// table alone makes about two dozen fonts each time it opens. Fifty
        /// openings left well over a thousand handles for the finaliser.
        ///
        /// Caching them makes the count fixed instead: about a dozen distinct
        /// fonts for the life of the program, however many times a dialog is
        /// opened. They are deliberately never disposed. A process-lifetime
        /// cache of a dozen handles is released by Windows when the program
        /// exits, and disposing one would pull it out from under every control
        /// still using it.
        ///
        /// THEREFORE: no caller may dispose a font from Theme. Nothing does
        /// today. A caller that needs its own font should construct it.
        /// </summary>
        private static Font Get(string family, double cssPixels, FontStyle style)
        {
            // Keyed on the three things that identify the font. The size goes
            // in as its exact point value rather than the CSS pixels, so two
            // different pixel sizes that land on the same point size share.
            float points = Pt(cssPixels);
            string key = family + "|"
                         + points.ToString("R", CultureInfo.InvariantCulture) + "|"
                         + ((int)style).ToString(CultureInfo.InvariantCulture);

            // The UI thread is the only caller - every call site is a control
            // being built - but the lock costs nothing at this call rate and
            // means a future background use cannot corrupt the dictionary.
            lock (_cacheLock)
            {
                Font cached;
                if (_cache.TryGetValue(key, out cached)) return cached;

                Font made = new Font(family, points, style, GraphicsUnit.Point);
                _cache[key] = made;
                return made;
            }
        }

        /// <summary>
        /// Returns the first installed family from the list, or the fallback when
        /// none of them are present.
        /// </summary>
        private static string Pick(string[] wanted, string fallback)
        {
            try
            {
                using (InstalledFontCollection installed = new InstalledFontCollection())
                {
                    FontFamily[] families = installed.Families;
                    foreach (string name in wanted)
                    {
                        foreach (FontFamily family in families)
                        {
                            if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase))
                            {
                                return name;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Font enumeration can fail on a locked-down machine. The
                // fallback below is always available.
            }

            return fallback;
        }
    }
}
