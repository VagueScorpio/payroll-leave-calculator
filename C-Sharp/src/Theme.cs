// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.10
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
using System.Drawing;
using System.Drawing.Text;

namespace DecimalTimeCalculator
{
    internal static class Theme
    {
        private static string _sansName;
        private static string _monoName;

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
            return new Font(SansName, Pt(cssPixels), FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font SansBold(double cssPixels)
        {
            return new Font(SansName, Pt(cssPixels), FontStyle.Bold, GraphicsUnit.Point);
        }

        public static Font SansUnderline(double cssPixels)
        {
            return new Font(SansName, Pt(cssPixels), FontStyle.Underline, GraphicsUnit.Point);
        }

        public static Font Mono(double cssPixels)
        {
            return new Font(MonoName, Pt(cssPixels), FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font MonoBold(double cssPixels)
        {
            return new Font(MonoName, Pt(cssPixels), FontStyle.Bold, GraphicsUnit.Point);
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
